using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Notepad.NeoEdit;

/// <summary>Optional colors for syntax highlighting, selection, and search in a NeoEditor.</summary>
public sealed class EditorPalette(
    Color keyword, Color textLiteral, Color comment, Color number, Color type,
    Color selection, Color selectionOutline, Color searchFill, Color searchOutline)
{
    internal IBrush[] SyntaxBrushes { get; } =
    [
        new ImmutableSolidColorBrush(keyword), new ImmutableSolidColorBrush(textLiteral),
        new ImmutableSolidColorBrush(comment), new ImmutableSolidColorBrush(number), new ImmutableSolidColorBrush(type)
    ];

    internal IBrush Selection { get; } = new ImmutableSolidColorBrush(selection);
    internal Pen SelectionOutline { get; } = new(new ImmutableSolidColorBrush(selectionOutline));
    internal IBrush SearchFill { get; } = new ImmutableSolidColorBrush(searchFill);
    internal Pen SearchOutline { get; } = new(new ImmutableSolidColorBrush(searchOutline));
}
