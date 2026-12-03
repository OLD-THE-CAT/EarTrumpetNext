using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace EarTrumpet.UI.Converters;

/// <summary>
///     Maps the Segoe MDL2 glyph of a settings page to its colored icon from UI/Icons/FluentColorIcons.xaml,
///     shown in the settings window's navigation pane. Returns null for pages without one (e.g. add-on pages
///     with their own glyph), so the view can fall back to the monochrome icon.
/// </summary>
public class GlyphToColorIconConverter : IValueConverter
{
    private static readonly Dictionary<string, string> s_iconKeys = new()
    {
        ["\xE771"] = "FluentColorIcon.PaintBrush",      // Appearance
        ["\xE962"] = "FluentColorIcon.ComputerMouse",   // Mouse settings
        ["\xE902"] = "FluentColorIcon.PeopleCommunity", // Community settings
        ["\xED1A"] = "FluentColorIcon.AppsList",        // Hidden items
        ["\xE765"] = "FluentColorIcon.Keyboard",        // Shortcuts
        ["\xE946"] = "FluentColorIcon.Information",     // About, About this add-on
        ["\xE945"] = "FluentColorIcon.HighVoltage",     // Actions
    };

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string glyph && s_iconKeys.TryGetValue(glyph, out var key))
        {
            return Application.Current?.TryFindResource(key) as ImageSource;
        }

        return null;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
