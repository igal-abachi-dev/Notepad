using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

namespace Notepad.NeoEdit;

public sealed partial class NeoEditor
{
    public static readonly StyledProperty<bool> HighlightMatchingPairsProperty =
        AvaloniaProperty.Register<NeoEditor, bool>(nameof(HighlightMatchingPairs));
    public static readonly StyledProperty<bool> HighlightSelectionMatchesProperty =
        AvaloniaProperty.Register<NeoEditor, bool>(nameof(HighlightSelectionMatches));

    public bool HighlightMatchingPairs { get => GetValue(HighlightMatchingPairsProperty); set => SetValue(HighlightMatchingPairsProperty, value); }
    public bool HighlightSelectionMatches { get => GetValue(HighlightSelectionMatchesProperty); set => SetValue(HighlightSelectionMatchesProperty, value); }

    private const int MatchingTextLimit = 64 * 1024;
    private const int MaximumHighlightedSelection = 256;
    private static readonly Pen LightPairOutline = new(Brush.Parse("#486D9D"));
    private static readonly Pen DarkPairOutline = new(Brush.Parse("#8DB9FF"));
    private DispatcherTimer? _matchingTimer;
    private long _matchingGeneration;
    private (long Document, long Selection) _matchingVersion = (-1, -1);
    private EditorTextMatches.Pair? _matchedPair;
    private IReadOnlyList<(int Start, int Length)> _selectedOccurrences = [];

    private bool CanHighlightSelectedText => HighlightSelectionMatches && !HasColumnSelection &&
        SelectionLength is > 0 and <= MaximumHighlightedSelection && ActiveSearchMatch == null;

    internal EditorTextMatches.Pair? MatchedPair => HighlightMatchingPairs && SelectionLength == 0 &&
        _matchingVersion == (DocumentVersion, SelectionVersion) ? _matchedPair : null;
    internal IReadOnlyList<(int Start, int Length)> SelectedOccurrences => CanHighlightSelectedText &&
        _matchingVersion == (DocumentVersion, SelectionVersion) ? _selectedOccurrences : [];

    private void StopMatchHighlights()
    {
        _matchingTimer?.Stop();
        _matchingGeneration++;
    }

    private void QueueMatchHighlights(bool viewportChanged = false)
    {
        if (viewportChanged && !CanHighlightSelectedText) return;
        if (!HighlightMatchingPairs && !HighlightSelectionMatches && _matchingTimer == null) return;
        StopMatchHighlights();
        if (!this.IsAttachedToVisualTree() || TextLength == 0 ||
            !(HighlightMatchingPairs && SelectionLength == 0 && !viewportChanged || CanHighlightSelectedText)) return;
        _matchingTimer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(60), DispatcherPriority.Background, async (_, _) =>
        {
            long generation = _matchingGeneration;
            try { await RefreshMatchHighlightsAsync(); }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                Trace.TraceWarning("Editor match highlights failed: {0}", ex.GetType().Name);
                if (generation == _matchingGeneration)
                {
                    _matchingVersion = (-1, -1);
                    _matchedPair = null;
                    _selectedOccurrences = [];
                    InvalidateVisual();
                }
            }
        });
        _matchingTimer.Start();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        QueueMatchHighlights();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        StopMatchHighlights();
        base.OnDetachedFromVisualTree(e);
    }

    private async Task RefreshMatchHighlightsAsync()
    {
        _matchingTimer!.Stop();
        long generation = _matchingGeneration;
        var version = (DocumentVersion, SelectionVersion);
        int caret = CaretOffset, selectedStart = SelectionStart;
        var language = Language;

        string? view = null, selected = null, pairText = null;
        int viewStart = 0, pairStart = 0;
        if (CanHighlightSelectedText)
        {
            string query = GetSelectedText();
            if (!string.IsNullOrWhiteSpace(query))
            {
                selected = query;
                var visible = GetVisibleTextRange();
                viewStart = Math.Max(0, visible.Start - query.Length + 1);
                int end = (int)Math.Min(Math.Min((long)visible.End + query.Length - 1, TextLength), (long)viewStart + MatchingTextLimit);
                view = _doc.GetTextInRange(viewStart, end - viewStart);
            }
        }
        else if (HighlightMatchingPairs && SelectionLength == 0)
        {
            int near = Math.Max(0, caret - 1);
            if (EditorTextMatches.IsMarkup(language) ||
                EditorTextMatches.IsNearBracket(_doc.GetTextInRange(near, Math.Min(2, TextLength - near))))
            {
                pairStart = Math.Max(0, caret - MatchingTextLimit / 2);
                int end = (int)Math.Min(TextLength, (long)caret + MatchingTextLimit / 2);
                pairText = _doc.GetTextInRange(pairStart, end - pairStart);
            }
        }

        var pair = default(EditorTextMatches.Pair?);
        IReadOnlyList<(int Start, int Length)> occurrences = [];
        if (pairText != null || view != null)
        {
            (pair, occurrences) = await Task.Run(() =>
            {
                var local = pairText == null ? null : EditorTextMatches.FindPair(pairText, caret - pairStart, language);
                if (local is { } found)
                    local = new((found.First.Start + pairStart, found.First.Length), (found.Second.Start + pairStart, found.Second.Length));
                var matches = view == null || selected == null ? [] : EditorTextMatches.Occurrences(view, selected, viewStart, selectedStart);
                return (local, matches);
            });
        }

        if (generation != _matchingGeneration || version != (DocumentVersion, SelectionVersion)) return;
        _matchingVersion = version;
        _matchedPair = pair;
        _selectedOccurrences = occurrences;
        InvalidateVisual();
    }

    private void DrawOccurrenceHighlights(DrawingContext context, LineLayout row, Point origin, int lineStart,
        IReadOnlyList<(int Start, int Length)> occurrences, ref int first, IBrush selection)
    {
        while (first < occurrences.Count && occurrences[first].Start + occurrences[first].Length <= lineStart) first++;
        if (first == occurrences.Count || occurrences[first].Start > lineStart + row.Length) return;
        using var opacity = context.PushOpacity(0.55);
        for (int i = first; i < occurrences.Count && occurrences[i].Start <= lineStart + row.Length; i++)
            DrawTextDecoration(context, row, origin, lineStart, occurrences[i], selection, outline: null);
    }

    private void DrawPairHighlights(DrawingContext context, LineLayout row, Point origin, int lineStart, EditorTextMatches.Pair pair)
    {
        var outline = Palette?.SelectionOutline ?? (ActualThemeVariant == ThemeVariant.Dark ? DarkPairOutline : LightPairOutline);
        DrawTextDecoration(context, row, origin, lineStart, pair.First, fill: null, outline);
        DrawTextDecoration(context, row, origin, lineStart, pair.Second, fill: null, outline);
    }
}
