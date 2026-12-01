using EarTrumpet.DataModel;
using EarTrumpet.Extensions;
using EarTrumpet.Interop;
using EarTrumpet.Interop.Helpers;
using EarTrumpet.UI.Helpers;
using EarTrumpet.UI.Themes;
using EarTrumpet.UI.ViewModels;
using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace EarTrumpet.UI.Views;

public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        Trace.WriteLine("SettingsWindow .ctor");
        Closed += (_, __) => Trace.WriteLine("SettingsWindow Closed");

        InitializeComponent();
        UpdateTitleIcon();

        SourceInitialized += (sender, __) =>
        {
            this.Cloak();
            this.EnableRoundedCornersIfApplicable();
            ApplyBackdrop();

            if (App.Settings.SettingsWindowPlacement != null)
            {
                User32.SetWindowPlacement(new WindowInteropHelper((Window)sender).Handle, App.Settings.SettingsWindowPlacement.Value);
            }
        };

        // Follow the Appearance setting and light/dark/high contrast switches while the window is open.
        App.Settings.WindowBackdropChanged += OnWindowBackdropChanged;
        Manager.Current.ThemeChanged += OnThemeChanged;
        Closed += (_, __) =>
        {
            App.Settings.WindowBackdropChanged -= OnWindowBackdropChanged;
            Manager.Current.ThemeChanged -= OnThemeChanged;
        };

        // "Find a setting" results scroll to the setting once its page is shown.
        DataContextChanged += (_, e) =>
        {
            if (e.OldValue is SettingsViewModel oldViewModel)
            {
                oldViewModel.SettingRevealRequested -= OnSettingRevealRequested;
            }
            if (e.NewValue is SettingsViewModel newViewModel)
            {
                newViewModel.SettingRevealRequested += OnSettingRevealRequested;
            }
        };
        Closed += (_, __) =>
        {
            if (DataContext is SettingsViewModel viewModel)
            {
                viewModel.SettingRevealRequested -= OnSettingRevealRequested;
            }
        };

        StateChanged += OnWindowStateChanged;

        Closing += (sender, __) =>
        {
            if (User32.GetWindowPlacement(new WindowInteropHelper((Window)sender).Handle, out var placement))
            {
                App.Settings.SettingsWindowPlacement = placement;
            }
        };
    }

    private void OnWindowBackdropChanged(object sender, WindowBackdrop backdrop) => ApplyBackdrop();

    // Runs after the new page has been laid out, so its cards exist and have positions.
    private void OnSettingRevealRequested(string title) =>
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => RevealSetting(title));

    // Scrolls the card whose title is the given text near the top of the page and moves keyboard focus to its control.
    private void RevealSetting(string title)
    {
        var text = FindDescendant<TextBlock>(PageContent, t => t.Text == title);
        if (text == null)
        {
            return;
        }

        FrameworkElement card = FindAncestor<HeaderedContentControl>(text, PageContent);
        card ??= FindAncestor<Button>(text, PageContent);
        card ??= text;
        var scrollViewer = PageContent.FindVisualParent<ScrollViewer>();
        if (scrollViewer != null)
        {
            var top = card.TransformToAncestor(scrollViewer).Transform(new Point(0, 0)).Y;
            scrollViewer.ScrollToVerticalOffset(Math.Max(0, scrollViewer.VerticalOffset + top - 16));
        }

        var control = card is Button ? card : FindDescendant<Control>(card, c => c.Focusable && c.IsTabStop && c.IsEnabled && c.IsVisible);
        control?.Focus();
    }

    private static T FindDescendant<T>(DependencyObject root, Func<T, bool> predicate) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match && predicate(match))
            {
                return match;
            }

            var found = FindDescendant(child, predicate);
            if (found != null)
            {
                return found;
            }
        }
        return null;
    }

    private static T FindAncestor<T>(DependencyObject element, DependencyObject stopAt) where T : DependencyObject
    {
        for (var current = VisualTreeHelper.GetParent(element); current != null && current != stopAt; current = VisualTreeHelper.GetParent(current))
        {
            if (current is T match)
            {
                return match;
            }
        }
        return null;
    }

    private void OnThemeChanged()
    {
        ApplyBackdrop();
        UpdateTitleIcon();
    }

    // The dark-glyph icon on light windows and the light-glyph one on dark windows (Settings > Appearance > Theme).
    private void UpdateTitleIcon()
    {
        var key = SystemSettings.IsLightTheme ? "EarTrumpetIconLight" : "EarTrumpetIconDark";
        TitleIcon.Source = (ImageSource)new ImageSourceConverter().ConvertFromString((string)FindResource(key));
    }

    private void ApplyBackdrop()
    {
        var isActive = WindowBackdropHelper.Apply(this, App.Settings.WindowBackdrop);
        Trace.WriteLine($"SettingsWindow ApplyBackdrop: {App.Settings.WindowBackdrop} active={isActive}");
    }

    private void OnWindowStateChanged(object sender, EventArgs e)
    {
        var chrome = System.Windows.Shell.WindowChrome.GetWindowChrome(this);
        chrome.ResizeBorderThickness = WindowState == WindowState.Maximized ? new Thickness(0) : SystemParameters.WindowResizeBorderThickness;

        if (WindowState == WindowState.Maximized)
        {
            WindowSizeHelper.RestrictMaximizedSizeToWorkArea(this);
        }
    }
}
