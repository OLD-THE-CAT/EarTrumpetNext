using EarTrumpet.DataModel;
using EarTrumpet.Extensions;
using EarTrumpet.UI.Helpers;
using EarTrumpet.UI.Themes;
using EarTrumpet.UI.ViewModels;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace EarTrumpet.UI.Views;

/// <summary>
///     The first-run welcome window (see WelcomeViewModel). The slides cross-fade; they move on by themselves every few
///     seconds, except while the mouse is over the gallery or the window isn't active, and a manual change restarts the
///     wait.
/// </summary>
public partial class WelcomeWindow : Window
{
    private static readonly TimeSpan AutoAdvanceInterval = TimeSpan.FromSeconds(5);
    private static readonly Duration FadeDuration = new(TimeSpan.FromMilliseconds(350));

    private readonly WelcomeViewModel _viewModel;
    private readonly DispatcherTimer _timer;

    internal WelcomeWindow(WelcomeViewModel viewModel)
    {
        Trace.WriteLine("WelcomeWindow .ctor");
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        UpdateTitleIcon();

        SourceInitialized += (_, __) =>
        {
            this.EnableRoundedCornersIfApplicable();
            ApplyBackdrop();
        };
        App.Settings.WindowBackdropChanged += OnWindowBackdropChanged;
        Manager.Current.ThemeChanged += OnThemeChanged;

        ShowSlide(animate: false);
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;

        _timer = new DispatcherTimer { Interval = AutoAdvanceInterval };
        _timer.Tick += (_, __) =>
        {
            if (IsActive && !Gallery.IsMouseOver)
            {
                _viewModel.SelectedIndex++;
            }
        };
        _timer.Start();

        PreviewKeyDown += OnPreviewKeyDown;
        Closed += (_, __) =>
        {
            Trace.WriteLine("WelcomeWindow Closed");
            _timer.Stop();
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            App.Settings.WindowBackdropChanged -= OnWindowBackdropChanged;
            Manager.Current.ThemeChanged -= OnThemeChanged;
        };
    }

    private void OnViewModelPropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(WelcomeViewModel.SelectedIndex))
        {
            ShowSlide(animate: Manager.Current.AnimationsEnabled);

            // A manual change gets the full time on its slide too.
            _timer.Stop();
            _timer.Start();
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var isRtl = FlowDirection == FlowDirection.RightToLeft;
        switch (e.Key)
        {
            case Key.Left:
                _viewModel.SelectedIndex += isRtl ? 1 : -1;
                e.Handled = true;
                break;
            case Key.Right:
                _viewModel.SelectedIndex += isRtl ? -1 : 1;
                e.Handled = true;
                break;
            case Key.Escape:
                Close();
                e.Handled = true;
                break;
        }
    }

    // Two layers take turns: the new slide goes on the hidden one, which is raised above the shown one and fades in over
    // it (the pictures are opaque, so the one below needs no fading out). Both stay under the frame and the arrows.
    private void ShowSlide(bool animate)
    {
        var picture = LoadPicture(_viewModel.CurrentSlide.Image);
        var (shown, hidden) = Panel.GetZIndex(SlideFront) > Panel.GetZIndex(SlideBack) ? (SlideFront, SlideBack) : (SlideBack, SlideFront);

        hidden.Background = picture;
        Panel.SetZIndex(hidden, -1);
        Panel.SetZIndex(shown, -2);
        if (animate)
        {
            hidden.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, FadeDuration) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut } });
        }
        else
        {
            hidden.BeginAnimation(OpacityProperty, null);
            hidden.Opacity = 1;
        }
    }

    // Decoded at the gallery's size in pixels: the pictures are made for up to 200% scale.
    private ImageBrush LoadPicture(Uri uri)
    {
        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = uri;
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = (int)Math.Ceiling(Gallery.Width * VisualTreeHelper.GetDpi(this).DpiScaleX);
            image.EndInit();
            image.Freeze();
            return new ImageBrush(image) { Stretch = Stretch.UniformToFill };
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"WelcomeWindow LoadPicture {uri}: {ex.Message}");
            return null;
        }
    }

    private void OnWindowBackdropChanged(object sender, WindowBackdrop backdrop) => ApplyBackdrop();

    private void OnThemeChanged()
    {
        ApplyBackdrop();
        UpdateTitleIcon();
    }

    private void ApplyBackdrop() => WindowBackdropHelper.Apply(this, App.Settings.WindowBackdrop);

    private void UpdateTitleIcon()
    {
        var key = SystemSettings.IsLightTheme ? "EarTrumpetIconLight" : "EarTrumpetIconDark";
        TitleIcon.Source = (ImageSource)new ImageSourceConverter().ConvertFromString((string)FindResource(key));
    }
}
