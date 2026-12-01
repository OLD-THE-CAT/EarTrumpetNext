using System.Collections.Generic;
using System.Windows;

namespace EarTrumpet.UI.Helpers;

/// <summary>
///     Applies a <see cref="LayoutDensity"/> by overriding the Mutable_* sizes from UI\Mutable.xaml.
///     Every consumer references them as DynamicResource, so open windows re-layout immediately.
/// </summary>
public static class LayoutDensityHelper
{
    private record Sizes(
        double AppIconSize,
        double SliderThumbHeight,
        double SliderThumbWidth,
        double SliderHeight,
        double IconCellWidth,
        double VolumeCellWidth,
        double DeviceTitleCellHeight,
        double AppItemCellHeight,
        double DeviceItemCellHeight,
        double ExpandCollapseButtonGlyphFontSize,
        double AppVolumeTextFontSize,
        double DeviceVolumeTextFontSize,
        double LargeWindowTextFontSize,
        double AppIconTextFontSize,
        double FlyoutWidth,
        double ModernThumbSize,
        double ModernThumbInnerMargin,
        double ModernThumbDotOnlyMargin,
        double MuteButtonSize);

    // Standard must match UI\Mutable.xaml (the upstream look).
    private static readonly Dictionary<LayoutDensity, Sizes> s_sizes = new()
    {
        [LayoutDensity.Standard] = new(24, 24, 8, 32, 65, 63, 44, 44, 54, 12, 18, 24, 15, 16, 360, 20, 4, 3, 34),
        [LayoutDensity.Compact] = new(20, 18, 7, 26, 50, 52, 34, 32, 40, 11, 15, 19, 14, 13, 320, 18, 4, 3, 28),
        [LayoutDensity.VeryCompact] = new(16, 14, 6, 20, 38, 42, 26, 24, 30, 10, 13, 15, 12, 10, 280, 14, 3, 2, 22),
    };

    public static void Apply(LayoutDensity density)
    {
        if (!s_sizes.TryGetValue(density, out var s))
        {
            s = s_sizes[LayoutDensity.Standard];
        }

        var resources = Application.Current.Resources;
        resources["Mutable_AppIconSize"] = s.AppIconSize;
        resources["Mutable_SliderThumbHeight"] = s.SliderThumbHeight;
        resources["Mutable_SliderThumbWidth"] = s.SliderThumbWidth;
        resources["Mutable_SliderHeight"] = s.SliderHeight;
        resources["Mutable_IconCellWidth"] = new GridLength(s.IconCellWidth);
        resources["Mutable_VolumeCellWidth"] = new GridLength(s.VolumeCellWidth);
        resources["Mutable_DeviceTitleCellHeight"] = s.DeviceTitleCellHeight;
        resources["Mutable_AppItemCellHeight"] = s.AppItemCellHeight;
        resources["Mutable_DeviceItemCellHeight"] = s.DeviceItemCellHeight;
        resources["Mutable_ExpandCollapseButtonGlyphFontSize"] = s.ExpandCollapseButtonGlyphFontSize;
        resources["Mutable_AppVolumeTextFontSize"] = s.AppVolumeTextFontSize;
        resources["Mutable_DeviceVolumeTextFontSize"] = s.DeviceVolumeTextFontSize;
        resources["Mutable_LargeWindowTextFontSize"] = s.LargeWindowTextFontSize;
        resources["Mutable_AppIconTextFontSize"] = s.AppIconTextFontSize;
        resources["Mutable_FlyoutWidth"] = s.FlyoutWidth;
        resources["Mutable_ModernThumbSize"] = s.ModernThumbSize;
        resources["Mutable_ModernThumbInnerMargin"] = new Thickness(s.ModernThumbInnerMargin);
        resources["Mutable_ModernThumbDotOnlyMargin"] = new Thickness(s.ModernThumbDotOnlyMargin);
        resources["Mutable_MuteButtonSize"] = s.MuteButtonSize;
    }
}
