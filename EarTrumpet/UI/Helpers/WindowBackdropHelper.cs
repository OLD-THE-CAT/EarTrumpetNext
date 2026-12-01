using EarTrumpet.DataModel;
using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Windows.Win32;
using Windows.Win32.Graphics.Dwm;
using Windows.Win32.UI.Controls;

namespace EarTrumpet.UI.Helpers;

/// <summary>
///     Puts a Windows 11 system material (Mica, Mica Alt, Acrylic) behind a non-layered WPF window,
///     or a solid Windows 11 background color when the material is off or unavailable.
/// </summary>
internal static class WindowBackdropHelper
{
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;

    // DWM_SYSTEMBACKDROP_TYPE
    private const int DWMSBT_NONE = 1;
    private const int DWMSBT_MAINWINDOW = 2;      // Mica
    private const int DWMSBT_TRANSIENTWINDOW = 3; // Acrylic
    private const int DWMSBT_TABBEDWINDOW = 4;    // Mica Alt

    // DWMWA_SYSTEMBACKDROP_TYPE is available starting with Windows 11 22H2.
    public static bool IsSupported => Environment.OSVersion.Version.Build >= 22621;

    /// <summary>
    ///     Applies the backdrop and the light/dark window frame. Returns true when a system material is
    ///     drawn behind the window, i.e. when the window content should stay translucent.
    /// </summary>
    public static bool Apply(Window window, WindowBackdrop backdrop)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero)
        {
            return false;
        }

        var isDark = !SystemSettings.IsLightTheme;
        SetAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, isDark ? 1 : 0);

        var effective = IsSupported && !SystemParameters.HighContrast ? backdrop : WindowBackdrop.None;
        var isActive = false;
        if (IsSupported)
        {
            var hr = SetAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ToDwmValue(effective));
            isActive = effective != WindowBackdrop.None && hr >= 0;
            if (!isActive && effective != WindowBackdrop.None)
            {
                Trace.WriteLine($"WindowBackdropHelper Apply: {effective} rejected (0x{hr:X8})");
                SetAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, DWMSBT_NONE);
            }
        }

        if (isActive)
        {
            // The material only shows where the frame covers the client area and WPF clears to transparent.
            var margins = new MARGINS { cxLeftWidth = -1, cxRightWidth = -1, cyTopHeight = -1, cyBottomHeight = -1 };
            unsafe
            {
                _ = PInvoke.DwmExtendFrameIntoClientArea(new HWND(hwnd.ToPointer()), &margins);
            }
        }

        var source = HwndSource.FromHwnd(hwnd);
        if (source?.CompositionTarget != null)
        {
            source.CompositionTarget.BackgroundColor = isActive ? Colors.Transparent : GetSolidBackgroundColor(isDark);
        }

        return isActive;
    }

    // Windows 11 "SolidBackgroundFillColorBase".
    public static Color GetSolidBackgroundColor(bool isDark)
    {
        if (SystemParameters.HighContrast)
        {
            return SystemColors.WindowColor;
        }

        return isDark ? Color.FromRgb(0x20, 0x20, 0x20) : Color.FromRgb(0xF3, 0xF3, 0xF3);
    }

    private static int ToDwmValue(WindowBackdrop backdrop) => backdrop switch
    {
        WindowBackdrop.Mica => DWMSBT_MAINWINDOW,
        WindowBackdrop.MicaAlt => DWMSBT_TABBEDWINDOW,
        WindowBackdrop.Acrylic => DWMSBT_TRANSIENTWINDOW,
        _ => DWMSBT_NONE,
    };

    private static int SetAttribute(IntPtr hwnd, int attribute, int value)
    {
        unsafe
        {
            return PInvoke.DwmSetWindowAttribute(new HWND(hwnd.ToPointer()), (DWMWINDOWATTRIBUTE)attribute, &value, sizeof(int)).Value;
        }
    }
}
