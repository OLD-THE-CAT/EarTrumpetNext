using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace EarTrumpet.UI.Converters;

/// <summary>
///     Maps a Segoe MDL2 glyph that view models declare (settings pages, popup toolbar buttons, menu check marks)
///     to the matching 16 px Fluent UI System Icons geometry from UI/Icons/FluentIcons.xaml. Returns null for
///     glyphs without a mapping (e.g. add-on pages), so the view can fall back to drawing the font glyph.
/// </summary>
public class GlyphToFluentIconConverter : IValueConverter
{
    private static readonly Dictionary<string, string> s_iconKeys = new()
    {
        ["\xE765"] = "FluentIcon.Keyboard_16",        // Shortcuts
        ["\xE771"] = "FluentIcon.PaintBrush_16",      // Appearance
        ["\xE962"] = "FluentIcon.CursorHover_16",     // Mouse settings
        ["\xE902"] = "FluentIcon.PeopleCommunity_16", // Community settings
        ["\xE946"] = "FluentIcon.Info_16",            // About, About this add-on
        ["\xE945"] = "FluentIcon.Flash_16",           // Actions
        ["\xE8BB"] = "FluentIcon.Dismiss_16",         // Close (app/device popup toolbar)
        ["\xE8AB"] = "FluentIcon.ArrowSwap_16",       // Move app to another device
        ["\xE10C"] = "FluentIcon.MoreHorizontal_16",  // Add-on menu
        ["\xE0E7"] = "FluentIcon.Checkmark_16",       // Checked menu item
        ["\xE767"] = "FluentIcon.Speaker2_16",        // Windows sound settings (search result)
        ["\xE9E9"] = "FluentIcon.Options_16",         // Windows volume mixer (search result)
        ["\xED1A"] = "FluentIcon.EyeOff_16",          // Hide from the flyout (popup toolbar), Hidden items page
    };

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string glyph && s_iconKeys.TryGetValue(glyph, out var key))
        {
            return Application.Current?.TryFindResource(key) as Geometry;
        }

        return null;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
