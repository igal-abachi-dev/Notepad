using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Notepad.NeoEdit;
using NotepadAvalonia.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace NotepadAvalonia.Services;

internal static class NotepadThemes
{
    private sealed record Preset(EditorTheme Id, string Header, ThemeVariant Variant, Swatches? Colors = null);

    private sealed record Swatches(uint Canvas, uint Text, uint Chrome, uint Raised, uint Border, uint Accent, uint Selection,
        uint Keyword, uint String, uint Comment, uint Number, uint Type);

    // Adapt each palette to NeoEditor's five token categories and keep text readable over the selection.
    private static readonly Preset[] Presets =
    [
        new(EditorTheme.System, "_System", ThemeVariant.Default),
        new(EditorTheme.Light, "_Light", ThemeVariant.Light),
        new(EditorTheme.Dark, "_Dark", ThemeVariant.Dark),
        new(EditorTheme.TokyoNight, "Tokyo Night", ThemeVariant.Dark,
            new(0x1A1B26, 0xC0CAF5, 0x16161E, 0x252638, 0x3B4261, 0x7AA2F7, 0x222C44,
                0xBB9AF7, 0x9ECE6A, 0x8A95B9, 0xFF9E64, 0x7DCFFF)),
        new(EditorTheme.GitHubLight, "GitHub Light", ThemeVariant.Light,
            new(0xFFFFFF, 0x1F2328, 0xF6F8FA, 0xF6F8FA, 0xD0D7DE, 0x0969DA, 0xE8F2FF,
                0xB51D2A, 0x0A3069, 0x59636E, 0x0550AE, 0x6639BA)),
        new(EditorTheme.GitHubDark, "GitHub Dark", ThemeVariant.Dark,
            new(0x0D1117, 0xE6EDF3, 0x010409, 0x161B22, 0x30363D, 0x58A6FF, 0x132334,
                0xFF7B72, 0xA5D6FF, 0x8E9BA9, 0x79C0FF, 0xD2A8FF)),
        new(EditorTheme.GruvboxDark, "Gruvbox Dark", ThemeVariant.Dark,
            new(0x282828, 0xEBDBB2, 0x1D2021, 0x32302F, 0x504945, 0xFABD2F, 0x333431,
                0xFF8171, 0xB8BB26, 0xB3A593, 0xD3869B, 0x8EC07C)),
        new(EditorTheme.AyuDark, "Ayu Dark", ThemeVariant.Dark,
            new(0x0B0E14, 0xBFBDB6, 0x080A10, 0x11151C, 0x303746, 0xE6B450, 0x1A232F,
                0xFF8F40, 0xAAD94C, 0x889399, 0xDFBFFF, 0x73B8FF)),
        new(EditorTheme.AyuMirage, "Ayu Mirage", ThemeVariant.Dark,
            new(0x1F2430, 0xCBCCC6, 0x191E2A, 0x252B38, 0x414A5C, 0xFFCC66, 0x2A313F,
                0xFFA759, 0xD5FF80, 0x9AA4B8, 0xDFBFFF, 0x73D0FF)),
        new(EditorTheme.OneDarkPro, "One Dark Pro", ThemeVariant.Dark,
            new(0x282C34, 0xABB2BF, 0x21252B, 0x2C313A, 0x3E4451, 0x61AFEF, 0x2F3643,
                0xD291E4, 0x98C379, 0x9AA4B3, 0xE0A871, 0xE5C07B)),
        new(EditorTheme.CatppuccinMocha, "Catppuccin Mocha", ThemeVariant.Dark,
            new(0x1E1E2E, 0xCDD6F4, 0x181825, 0x313244, 0x45475A, 0x89B4FA, 0x393A55,
                0xCBA6F7, 0xA6E3A1, 0xA6ADC8, 0xFAB387, 0x89DCEB)),
        new(EditorTheme.Dracula, "Dracula Dark", ThemeVariant.Dark,
            new(0x282A36, 0xF8F8F2, 0x21222C, 0x343746, 0x4D5067, 0xBD93F9, 0x333646,
                0xFF79C6, 0xF1FA8C, 0xA0AEDF, 0xBD93F9, 0x8BE9FD)),
        new(EditorTheme.RosePine, "Rosé Pine", ThemeVariant.Dark,
            new(0x191724, 0xE0DEF4, 0x13111D, 0x1F1D2E, 0x403D52, 0xC4A7E7, 0x272435,
                0xEB6F92, 0xF6C177, 0xA39DBC, 0xEA9A97, 0x9CCFD8)),
        new(EditorTheme.Nord, "Nord", ThemeVariant.Dark,
            new(0x2E3440, 0xD8DEE9, 0x242933, 0x3B4252, 0x4C566A, 0x88C0D0, 0x343F4F,
                0x9CB8D8, 0xA3BE8C, 0xA3AEC0, 0xD2AAC9, 0x8FBCBB)),
        new(EditorTheme.Everforest, "Everforest Dark", ThemeVariant.Dark,
            new(0x2D353B, 0xD3C6AA, 0x272E33, 0x343F44, 0x4F585E, 0xA7C080, 0x364041,
                0xF58E90, 0xA7C080, 0xAAB5A3, 0xDCA8C5, 0xDBBC7F)),
        new(EditorTheme.MonokaiPro, "Monokai Pro", ThemeVariant.Dark,
            new(0x2D2A2E, 0xFCFCFA, 0x221F22, 0x363237, 0x514B51, 0xFFD866, 0x3D3741,
                0xFF7599, 0xFFD866, 0xAEA6B2, 0xAB9DF2, 0x78DCE8)),
        new(EditorTheme.NightOwl, "Night Owl", ThemeVariant.Dark,
            new(0x011627, 0xD6DEEB, 0x01111D, 0x0B253A, 0x29455C, 0x82AAFF, 0x1D3B53,
                0xC792EA, 0xECC48D, 0x8CA7BD, 0xF78C6C, 0x82AAFF)),
        new(EditorTheme.Andromeda, "Andromeda", ThemeVariant.Dark,
            new(0x23262E, 0xD5CED9, 0x1B1D23, 0x2B2E37, 0x454957, 0x00E8C6, 0x303845,
                0xE488FA, 0x96E072, 0xAEA6BC, 0xF5AD49, 0x7CB7FF)),
        new(EditorTheme.SynthWave84, "SynthWave '84", ThemeVariant.Dark,
            new(0x262335, 0xFFFFFF, 0x241B2F, 0x332744, 0x4E3F62, 0xFF7EDB, 0x392C47,
                0xF4A0F8, 0xFFDE82, 0xAA9FC8, 0xF97E72, 0x72F1B8)),
        new(EditorTheme.Kanagawa, "Kanagawa Wave", ThemeVariant.Dark,
            new(0x1F1F28, 0xDCD7BA, 0x16161D, 0x2A2A37, 0x454558, 0x7E9CD8, 0x293247,
                0xBD9FDC, 0x98BB6C, 0x9C9B8D, 0xE294AE, 0x7FB4CA)),
        new(EditorTheme.Oxocarbon, "Oxocarbon", ThemeVariant.Dark,
            new(0x161616, 0xF2F4F8, 0x101010, 0x262626, 0x393939, 0x33B1FF, 0x282735,
                0xBE95FF, 0x08BDBA, 0xA8A8A8, 0xFF7EB6, 0x82CFFF)),
        new(EditorTheme.SolarizedDark, "Solarized Dark", ThemeVariant.Dark,
            new(0x002B36, 0x9CB0B2, 0x00232B, 0x073642, 0x245663, 0x55B3EC, 0x0B3D4C,
                0x64BFF3, 0x70C7B4, 0x8FA5A9, 0xE88D5D, 0xD1B354)),
        new(EditorTheme.SolarizedOsaka, "Solarized Osaka", ThemeVariant.Dark,
            new(0x002D38, 0xA0ABAD, 0x00141A, 0x0A333E, 0x27515B, 0x53C7BE, 0x103A46,
                0x9B9EFF, 0xB1D757, 0x94A9B0, 0xEF9678, 0x5ED6C9)),
        new(EditorTheme.SolarizedLight, "Solarized Light", ThemeVariant.Light,
            new(0xFDF6E3, 0x445960, 0xEEE8D5, 0xF5EEDC, 0xD3CCBA, 0x136596, 0xEEE9D7,
                0x116692, 0x0A6B65, 0x576A70, 0xA24216, 0x715518)),
        new(EditorTheme.Carbonfox, "Carbonfox", ThemeVariant.Dark,
            new(0x161616, 0xF2F4F8, 0x0D0D0D, 0x242424, 0x424242, 0x78A9FF, 0x2A2A2A,
                0xFF7EB6, 0x25BE6A, 0x969AA3, 0xBE95FF, 0x78A9FF)),
        new(EditorTheme.ModusVivendi, "Modus Vivendi", ThemeVariant.Dark,
            new(0x000000, 0xFFFFFF, 0x151515, 0x1E1E1E, 0x646464, 0x2FAFFF, 0x2A2A2A,
                0xB6A0FF, 0x6AE4B9, 0x989898, 0xF78FE7, 0x00D3D0)),
    ];

    internal static IEnumerable<(EditorTheme Id, string Header)> Choices =>
        Presets.Take(3).Concat(Presets.Skip(3).OrderBy(preset => preset.Header, StringComparer.OrdinalIgnoreCase))
            .Select(preset => (preset.Id, preset.Header));

    internal static void Apply(Application app, EditorTheme theme)
    {
        var preset = Array.Find(Presets, preset => preset.Id == theme) ?? Presets[0];
        app.RequestedThemeVariant = preset.Variant;

        var dictionaries = app.Resources.MergedDictionaries;
        var previous = dictionaries.OfType<ThemeResources>().FirstOrDefault();
        if (previous?.Theme == preset.Id) return;
        if (preset.Colors is not { } swatches)
        {
            if (previous != null) dictionaries.Remove(previous);
            return;
        }

        var next = new ThemeResources(preset.Id, swatches, preset.Variant == ThemeVariant.Dark);
        if (previous == null) dictionaries.Add(next);
        else dictionaries[dictionaries.IndexOf(previous)] = next;
    }

    private sealed class ThemeResources : ResourceDictionary
    {
        internal EditorTheme Theme { get; }

        internal ThemeResources(EditorTheme theme, Swatches swatches, bool dark)
        {
            Theme = theme;
            var canvas = Opaque(swatches.Canvas);
            var text = Opaque(swatches.Text);
            var chrome = Opaque(swatches.Chrome);
            var raised = Opaque(swatches.Raised);
            var border = Opaque(swatches.Border);
            var accent = Opaque(swatches.Accent);
            var selection = Opaque(swatches.Selection);
            var search = Opaque(dark ? 0xFFCC66u : 0x875705u);
            this["NotepadEditorPalette"] = new EditorPalette(Opaque(swatches.Keyword), Opaque(swatches.String),
                Opaque(swatches.Comment), Opaque(swatches.Number), Opaque(swatches.Type), selection, accent,
                Color.FromArgb(0x0D, search.R, search.G, search.B), search);

            SetBrush(canvas, "SystemControlBackgroundAltHighBrush", "TextControlBackground", "TextControlBackgroundFocused");
            SetBrush(chrome, "SystemRegionBrush", "SystemControlBackgroundChromeMediumLowBrush");
            SetBrush(raised, "MenuFlyoutPresenterBackground", "ComboBoxDropDownBackground", "ButtonBackground",
                "TextControlBackgroundPointerOver", "ComboBoxBackground");
            SetBrush(border, "SystemControlForegroundBaseLowBrush", "SystemControlForegroundBaseMediumLowBrush",
                "MenuFlyoutPresenterBorderBrush", "ComboBoxDropDownBorderBrush", "TextControlBorderBrush");
            SetBrush(text, "SystemControlForegroundBaseHighBrush", "MenuFlyoutItemForeground",
                "MenuFlyoutItemForegroundPointerOver", "MenuFlyoutItemForegroundPressed", "TextControlForeground",
                "TextControlForegroundFocused", "TextControlForegroundPointerOver",
                "ButtonForeground", "ButtonForegroundPointerOver", "ButtonForegroundPressed");
            SetBrush(selection, "MenuFlyoutItemBackgroundPointerOver", "MenuFlyoutItemBackgroundPressed", "TextControlSelectionHighlightColor");
            SetBrush(accent, "SystemControlHighlightAccentBrush", "TextControlBorderBrushFocused");
        }

        private static Color Opaque(uint rgb) => Color.FromUInt32(0xFF000000u | rgb);

        private void SetBrush(Color color, params string[] keys)
        {
            var brush = new SolidColorBrush(color);
            foreach (string key in keys) this[key] = brush;
        }
    }
}
