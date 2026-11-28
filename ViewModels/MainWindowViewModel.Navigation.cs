using CommunityToolkit.Mvvm.Input;
using Notepad.NeoEdit;
using NotepadAvalonia.Models;
using NotepadAvalonia.Services.Navigation;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace NotepadAvalonia.ViewModels;

public partial class MainWindowViewModel
{
    private sealed record NavigationLocation(DocumentModel Document, int Offset);
    private readonly List<NavigationLocation> _navigationHistory = [];
    private (long Version, SyntaxLanguage Language, string? Path, bool WindowsOnly) _definitionSource;
    private Task<DefinitionIndex?>? _definitionIndex;
    private CancellationTokenSource? _definitionCancellation;
    private bool _navigating;

    private (int Start, int Length)? GetDefinitionLinkAt(int offset)
    {
        var lookup = GetDefinitionIndex();
        return lookup is { IsCompletedSuccessfully: true } && lookup.Result?.Find(offset) is { } link
            ? (link.Start, link.Length) : null;
    }

    private bool BeginDefinitionJump(int offset)
    {
        if (_navigating || EditorControl is not { } editor || GetDefinitionIndex() is not { } lookup)
            return false;
        if (lookup.IsCompletedSuccessfully && lookup.Result?.Find(offset) == null) return false;
        _ = JumpToDefinitionAsync(offset, lookup, editor);
        return true;
    }

    private Task<DefinitionIndex?>? GetDefinitionIndex()
    {
        if (!DefinitionIndex.Supports(CurrentLanguage) || EditorControl is not { } editor ||
            editor.TextLength > DefinitionIndex.MaximumSourceSize) return null;
        var source = (Version: editor.DocumentVersion, Language: CurrentLanguage,
            Path: Document.IsUntitled ? null : Document.FilePath, WindowsOnly: Settings.WindowsOnlyLineEndings);
        if (_definitionIndex is { } cached && source == _definitionSource) return cached;

        ResetDefinitionLookup();
        _definitionSource = source;
        string text = editor.GetText();
        var cancellation = _definitionCancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        var request = _definitionIndex = Task.Run(() =>
        {
            try { return DefinitionIndex.Build(text, source.Path, source.Language, source.WindowsOnly, token); }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { return null; }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                Trace.TraceWarning("Definition lookup failed: {0}", ex.GetType().Name);
                return null;
            }
        });
        _ = RefreshDefinitionHoverAsync(request, editor);
        return request;
    }

    private async Task RefreshDefinitionHoverAsync(Task<DefinitionIndex?> request, NeoEditor editor)
    {
        try
        {
            await request;
            if (EditorControl == editor && _definitionIndex == request) editor.RefreshLinkHover();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Trace.TraceWarning("Definition hover failed: {0}", ex.GetType().Name);
        }
    }

    private void ResetDefinitionLookup()
    {
        _definitionCancellation?.Cancel();
        _definitionCancellation?.Dispose();
        _definitionCancellation = null;
        _definitionIndex = null;
    }

    private async Task JumpToDefinitionAsync(int offset, Task<DefinitionIndex?> request, NeoEditor editor)
    {
        var original = Document;
        long version = editor.DocumentVersion;
        long selection = editor.SelectionVersion;
        _navigating = true;
        NavigateBackCommand.NotifyCanExecuteChanged();
        try
        {
            var index = await request;
            if (EditorControl != editor || Document != original || _definitionIndex != request ||
                editor.DocumentVersion != version || editor.SelectionVersion != selection) return;
            if (index?.Find(offset) is not { } link)
            {
                editor.CaretOffset = offset;
                return;
            }

            var origin = new NavigationLocation(original, editor.CaretOffset);
            if (link.Definition.Path is { } path &&
                (!await CheckSaveChangesAsync() || Document != original || editor.DocumentVersion != version ||
                 !await LoadFileCoreAsync(path, requestedEncoding: null, appendLog: false, expectedVersion: link.Definition.Version)))
                return;
            if (EditorControl != editor || (link.Definition.Path != null &&
                (Document.SavedFileVersion != link.Definition.Version || editor.DocumentVersion != version + 1))) return;

            RememberNavigation(origin);
            editor.Focus();
            editor.CaretOffset = link.Definition.Offset;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            ReportOptionalFeatureFailure("Go to Definition", ex, "Could not open the definition.");
        }
        finally
        {
            _navigating = false;
            NavigateBackCommand.NotifyCanExecuteChanged();
        }
    }

    private void RememberNavigation(NavigationLocation origin)
    {
        if (_navigationHistory.Count == 32) _navigationHistory.RemoveAt(0);
        _navigationHistory.Add(origin);
        NavigateBackCommand.NotifyCanExecuteChanged();
    }

    private bool CanNavigateBack() => !_navigating && EditorControl != null && _navigationHistory.Count != 0;

    [RelayCommand(CanExecute = nameof(CanNavigateBack))]
    private async Task NavigateBackAsync()
    {
        if (!CanNavigateBack() || EditorControl is not { } editor) return;
        var original = Document;
        _navigating = true;
        NavigateBackCommand.NotifyCanExecuteChanged();
        try
        {
            while (_navigationHistory.Count > 0)
            {
                var target = _navigationHistory[^1];
                if (target.Document != original && target.Document.IsUntitled)
                {
                    _navigationHistory.RemoveAt(_navigationHistory.Count - 1);
                    continue;
                }
                string path = target.Document.FilePath;
                if (target.Document != original && path != original.FilePath &&
                    (!await CheckSaveChangesAsync() || Document != original ||
                     !await LoadFileAsync(path, target.Document.EncodingType, appendLog: false) || Document.FilePath != path)) return;
                if (EditorControl != editor) return;

                _navigationHistory.RemoveAt(_navigationHistory.Count - 1);
                editor.Focus();
                editor.CaretOffset = Math.Clamp(target.Offset, 0, editor.TextLength);
                return;
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            ReportOptionalFeatureFailure("Navigate Back", ex, "Could not return to the previous location.");
        }
        finally
        {
            _navigating = false;
            NavigateBackCommand.NotifyCanExecuteChanged();
        }
    }
}
