using EarTrumpet.Extensions;
using EarTrumpet.UI.Views;
using System;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Forms;

namespace EarTrumpet.UI.Controls;

public class AppPopup : Popup
{
    public AppPopup()
    {
        Opened += OnOpened;
    }

    // This is effectively custom placement, but not using PlacementMode.Custom.
    // - Display popup over target
    // - Calculate offset dynamically based on whether the popup is on a device or an app.
    // - Consider the monitor WorkArea when positioning, and do not cover the taskbar other other docked windows.
    private void OnOpened(object sender, EventArgs e)
    {
        var root = ((FrameworkElement)Child) ?? throw new ArgumentException("Child");
        var container = (FrameworkElement)PlacementTarget ?? throw new ArgumentException("PlacementTarget");
        var relativeTo = Window.GetWindow(this);

        var offsetFromWindow = container.TranslatePoint(new Point(0, 0), relativeTo);
        if ((string)container.Tag != DeviceView.DeviceListItemKey)
        {
            var headerHeight = (double)App.Current.Resources["Mutable_DeviceTitleCellHeight"];
            var popupBorderSize = (Thickness)App.Current.Resources["PopupBorderThickness"];
            var volumeListMargin = (Thickness)App.Current.Resources["VolumeAppListMargin"];

            // Adjust for the title bar, top border and top margin on the app list.
            offsetFromWindow.Y -= (headerHeight + volumeListMargin.Bottom + popupBorderSize.Top);
        }

        // The Windows 11 chrome (ModernDialogChrome) draws its card inside a transparent margin for the shadow:
        // move the popup out by that margin so the card itself still lines up with the row.
        var shadowMargin = Themes.Manager.Current.IsModernStyle ? (Thickness)App.Current.Resources["ModernPopupShadowMargin"] : new Thickness(0);
        offsetFromWindow.X -= shadowMargin.Left;
        offsetFromWindow.Y -= shadowMargin.Top;

        // Windows 11: the card is as wide as the device cards (inset by their side margins), so it sits inside the
        // window's border with a gap on both sides instead of covering the border.
        var sideInset = Themes.Manager.Current.IsModernStyle ? (Thickness)App.Current.Resources["ModernDeviceCardMargin"] : new Thickness(0);
        offsetFromWindow.X += sideInset.Left;

        Child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

        var screen = Screen.FromHandle(relativeTo.GetHandle());
        var scaledWorkArea = new Rect(screen.WorkingArea.Left / this.DpiX(),
                                      screen.WorkingArea.Top / this.DpiY(),
                                      screen.WorkingArea.Width / this.DpiX(),
                                      screen.WorkingArea.Height / this.DpiY());

        var popupHeight = root.DesiredSize.Height;
        var popupOriginYScreenCoordinates = (relativeTo.PointToScreen(new Point(0, 0)).Y / this.DpiY()) + offsetFromWindow.Y;
        // If we flow off the bottom
        if (popupOriginYScreenCoordinates + popupHeight > scaledWorkArea.Bottom)
        {
            popupOriginYScreenCoordinates = scaledWorkArea.Bottom - popupHeight;

            // If we also flow off the top
            if (popupOriginYScreenCoordinates < scaledWorkArea.Top)
            {
                popupOriginYScreenCoordinates = scaledWorkArea.Top;
                popupHeight = scaledWorkArea.Bottom - scaledWorkArea.Top;
            }
        }

        Width = ((FrameworkElement)PlacementTarget).ActualWidth - sideInset.Left - sideInset.Right + shadowMargin.Left + shadowMargin.Right;
        Height = popupHeight;
        Placement = PlacementMode.Absolute;
        HorizontalOffset = (relativeTo.PointToScreen(new Point(0, 0)).X / this.DpiX()) + offsetFromWindow.X;
        VerticalOffset = popupOriginYScreenCoordinates;

        Child.Focus();
    }
}
