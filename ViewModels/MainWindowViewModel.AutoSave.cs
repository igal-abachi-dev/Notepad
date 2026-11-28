using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NotepadAvalonia.Models;
using NotepadAvalonia.Services;
using System;
using System.Threading.Tasks;

namespace NotepadAvalonia.ViewModels;

public partial class MainWindowViewModel
{
    private DispatcherTimer? _autoSaveTimer;

    [ObservableProperty]
    private string? _autoSaveWarning;

    [RelayCommand]
    private void ToggleAutoSave()
    {
        if (Document.IsUntitled || Document.SavedFileVersion == null) return;
        Document.AutoSaveEnabled = !Document.AutoSaveEnabled;
        AutoSaveWarning = null;
        ScheduleAutoSave();
    }

    private bool CanAutoSave(DocumentModel document) =>
        Document == document && document is
        { AutoSaveEnabled: true, IsUntitled: false, IsModified: true, IsReadOnlyFile: false, SavedFileVersion: not null } &&
        OwnerWindow is { IsVisible: true } && EditorControl is { IsReadOnly: false } &&
        !IsEditorReadOnly && !_saveDecisionPending && !_savePickerPending && !_hardLinkPromptPending &&
        AutoSaveWarning == null;

    private void StopAutoSave() => _autoSaveTimer?.Stop();

    private void ScheduleAutoSave()
    {
        StopAutoSave();
        if (!CanAutoSave(Document)) return;
        _autoSaveTimer ??= new DispatcherTimer(TimeSpan.FromSeconds(1), DispatcherPriority.Background,
            async (_, _) => await RunAutoSaveAsync());
        _autoSaveTimer.Start();
    }

    private async Task RunAutoSaveAsync()
    {
        StopAutoSave();
        var document = Document;
        if (!CanAutoSave(document)) return;
        if (_saveIdle != null)
        {
            ScheduleAutoSave();
            return;
        }

        try
        {
            await SaveRevisionAsync(document, document.FilePath, document.SaveEncodingType, null,
                createNew: false, automatic: true);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            if (Document != document || !document.AutoSaveEnabled) return;
            StopAutoSave();
            System.Diagnostics.Trace.TraceWarning("Auto Save paused: {0}", ex.GetType().Name);
            AutoSaveWarning = ex switch
            {
                FileChangedException => "Auto Save paused. The file changed or was removed on disk. Use Save As to keep your edits.",
                _ when IsFileError(ex) => $"Auto Save paused. {ex.Message} Use Save to review the changes.",
                _ => "Auto Save paused. Use Save to review the changes."
            };
            ScheduleDraftCheckpoint();
        }
    }
}
