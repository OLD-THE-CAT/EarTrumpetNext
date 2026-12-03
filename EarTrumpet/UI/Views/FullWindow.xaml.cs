using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using EarTrumpet.Extensions;
using EarTrumpet.Interop;
using EarTrumpet.UI.Helpers;
using EarTrumpet.UI.Themes;
using EarTrumpet.UI.ViewModels;
using System.Windows.Controls.Primitives;
using Windows.Win32.UI.WindowsAndMessaging;

namespace EarTrumpet.UI.Views;

public partial class FullWindow : Window, IAppDragHost
{
    private readonly double _windowAndItemSize;
    private FullWindowViewModel ViewModel => (FullWindowViewModel)DataContext;

    public FullWindow()
    {
        Trace.WriteLine("FullWindow .ctor");
        Closed += (_, __) => Trace.WriteLine("FullWindow Closed");

        _windowAndItemSize = (double)App.Current.Resources["WindowAndItemSize"];

        InitializeComponent();

        // The layer behind the app/device popup shows the mixer blurred: blur a picture of it once per popup.
        LightDismissBorder.IsVisibleChanged += (_, e) =>
        {
            if ((bool)e.NewValue)
            {
                BlurredSnapshot.Apply(ContentRoot, LightDismissSnapshot, (double)FindResource("WindowBlurRadius"));
            }
            else
            {
                LightDismissSnapshot.Background = null;
            }
        };

        // The window is created each time the mixer opens, so the look is picked once here.
        _isWindows11Style = Manager.Current.IsModernStyle;
        if (_isWindows11Style)
        {
            ApplyWindows11Style();
        }
        else
        {
            AcrylicBrush.SetBackground(this, "AcrylicColor_Settings");
        }

        SourceInitialized += (sender, __) =>
        {
            this.Cloak();
            this.SetRoundedCornersIfApplicable(_isWindows11Style);

            if (_isWindows11Style)
            {
                ApplyBackdrop();
            }

            if (App.Settings.FullMixerWindowPlacement != null)
            {
                User32.SetWindowPlacement(new WindowInteropHelper((Window)sender).Handle, App.Settings.FullMixerWindowPlacement.Value);
            }
        };

        Closing += (sender, __) =>
        {
            if (User32.GetWindowPlacement(new WindowInteropHelper((Window)sender).Handle, out var placement))
            {
                App.Settings.FullMixerWindowPlacement = placement;
            }
        };

        // Auto-size on the first layout pass.
        SizeToContent = SizeToContent.WidthAndHeight;
        MaxWidth = FullWindowViewModel.SmallDeviceCountLimit * _windowAndItemSize;
        ContentRendered += (_, __) =>
        {
            // Update the size as devices change:
            ViewModel.AllDevices.CollectionChanged += OnDevicesChanged;
            OnDevicesChanged(null, null);
        };

        // AllDevices outlives this window; without this the closed window stays referenced by it.
        Closed += (_, __) =>
        {
            if (DataContext is FullWindowViewModel viewModel)
            {
                viewModel.AllDevices.CollectionChanged -= OnDevicesChanged;
            }
        };

        // An app dragged onto another device column moves there (AppDragDrop).
        _appDrag = new AppDragDrop(this, "FullWindow", BaseVisual, DragLayer, DragGhost,
            (app, device) => ViewModel.MoveApp(app, device), dragging => ViewModel.IsDraggingApp = dragging, DeviceList);
    }

    private readonly AppDragDrop _appDrag;
    AppDragDrop IAppDragHost.AppDrag => _appDrag;

    private readonly bool _isWindows11Style;

    // Settings > Appearance > Style = Windows 11: Mica (or the chosen background), Windows 11 caption buttons
    // and thin scroll bars, like the settings window. The device cards come from DeviceView.
    private void ApplyWindows11Style()
    {
        Style = (Style)FindResource("ModernDialogWindowStyle");
        Resources[typeof(ScrollBar)] = FindResource("W11ScrollBarStyle");

        // The Windows 10 acrylic layers would cover the system backdrop.
        AcrylicBackgroundActive.Visibility = Visibility.Collapsed;
        AcrylicBackgroundWhileDragging.Visibility = Visibility.Collapsed;
        AcrylicBackgroundInactive.Visibility = Visibility.Collapsed;
        Brush.SetBackground(ManyDevicesSpacer, "Transparent");

        TitleBar.MinHeight = 40;
        TitleText.Padding = new Thickness(16, 0, 12, 0);
        TitleText.FontSize = 12;
        Brush.SetForeground(TitleText, "W11TextPrimary");
        foreach (var button in new[] { MinimizeButton, CloseButton })
        {
            button.VerticalAlignment = VerticalAlignment.Top;
        }
        MinimizeButton.Style = (Style)FindResource("W11MinimizeButton");
        CloseButton.Style = (Style)FindResource("W11CloseButton");

        App.Settings.WindowBackdropChanged += OnWindowBackdropChanged;
        Manager.Current.ThemeChanged += ApplyBackdrop;
        Closed += (_, __) =>
        {
            App.Settings.WindowBackdropChanged -= OnWindowBackdropChanged;
            Manager.Current.ThemeChanged -= ApplyBackdrop;
        };
    }

    private void OnWindowBackdropChanged(object sender, WindowBackdrop backdrop) => ApplyBackdrop();

    private void ApplyBackdrop() => WindowBackdropHelper.Apply(this, App.Settings.WindowBackdrop);

    private void OnDevicesChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        if (ViewModel.AllDevices.Count == FullWindowViewModel.SmallDeviceCountLimit + 1 && e != null && e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Add)
        {
            // We're growing from auto-size to fixed-size, we need to make space for the padding at the bottom.
            MaxWidth = FullWindowViewModel.SmallDeviceCountLimit * _windowAndItemSize;
            UpdateLayout();
        }

        if (ViewModel.AllDevices.Count == 0)
        {
            // No devices panel with auto layout.
            MaxWidth = double.PositiveInfinity;
            MinHeight = 0;
        }
        else
        {
            // Pick a value so the user can't make the window too small by accident.
            MinHeight = 200;
            // Don't let the user expand past the last device.
            MaxWidth = 2 /* Window borders */ + 
                ViewModel.AllDevices.Count * _windowAndItemSize;
        }

        SizeToContent = ViewModel.IsManyDevicesMode ? SizeToContent.Manual : SizeToContent.WidthAndHeight;
        ResizeMode = ViewModel.IsManyDevicesMode ? ResizeMode.CanResize : ResizeMode.NoResize;
        this.RemoveWindowStyle(WINDOW_STYLE.WS_MAXIMIZEBOX);
    }
}
