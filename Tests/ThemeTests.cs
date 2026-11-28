using System;
using System.Linq;
using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Notepad.NeoEdit;
using NotepadAvalonia.Models;
using NotepadAvalonia.Services;
using Xunit;

namespace Notepad.Tests;

public class ThemeTests
{
    [AvaloniaFact]
    public void BuiltInPalettes_KeepTextLegibleOnCanvasSelectionAndSearch()
    {
        var app = Application.Current!;
        var originalVariant = app.RequestedThemeVariant;
        try
        {
            foreach (var (theme, name) in NotepadThemes.Choices.Skip(3))
            {
                NotepadThemes.Apply(app, theme);
                Assert.True(app.TryGetResource("NotepadEditorPalette", app.ActualThemeVariant, out var resource));
                var palette = Assert.IsType<EditorPalette>(resource);
                var canvas = GetColor("SystemControlBackgroundAltHighBrush");
                var text = GetColor("SystemControlForegroundBaseHighBrush");
                var selection = BrushColor(palette.Selection);
                var search = Composite(canvas, BrushColor(palette.SearchFill));

                foreach (var foreground in palette.SyntaxBrushes.Select(BrushColor).Prepend(text))
                    foreach (var background in new[] { canvas, selection, search })
                        Assert.True(Contrast(foreground, background) >= 4.5, $"{name}: {foreground} on {background}");

                Assert.True(Contrast(BrushColor(palette.SelectionOutline.Brush), selection) >= 3, name);
                Assert.True(Contrast(BrushColor(palette.SearchOutline.Brush), canvas) >= 3, name);
                Assert.True(Contrast(text, GetColor("MenuFlyoutPresenterBackground")) >= 4.5, name);
            }
        }
        finally
        {
            NotepadThemes.Apply(app, EditorTheme.System);
            app.RequestedThemeVariant = originalVariant;
        }

        Color GetColor(string key)
        {
            Assert.True(app.TryGetResource(key, app.ActualThemeVariant, out var brush));
            return BrushColor(brush);
        }
    }

    private static Color BrushColor(object? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;

    private static Color Composite(Color background, Color foreground) =>
        Color.FromRgb(Blend(background.R, foreground.R, foreground.A),
            Blend(background.G, foreground.G, foreground.A), Blend(background.B, foreground.B, foreground.A));

    private static byte Blend(byte under, byte over, byte alpha) => (byte)Math.Round((under * (255 - alpha) + over * alpha) / 255d);

    private static double Contrast(Color first, Color second)
    {
        double a = Luminance(first), b = Luminance(second);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static double Luminance(Color color) => 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);

    private static double Linear(byte channel)
    {
        double value = channel / 255d;
        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }
}
