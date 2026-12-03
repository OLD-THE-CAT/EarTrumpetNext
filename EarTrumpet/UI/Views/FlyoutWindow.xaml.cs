using EarTrumpet.Extensions;
using EarTrumpet.Interop;
using EarTrumpet.Interop.Helpers;
using EarTrumpet.UI.Helpers;
using EarTrumpet.UI.ViewModels;
using System;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Threading;
using Windows.Win32.UI.WindowsAndMessaging;

namespace EarTrumpet.UI.Views;

public partial class FlyoutWindow : IAppDragHost
{
    private readonly IFlyoutViewModel _viewModel;

    // When the flyout is opened with the mouse we don't want the black keyboard focus rectangle on the first device.
    // WPF treats window activation as keyboard input, so it can draw that rectangle *after* we focus the device
    // (Activate/SetForegroundWindow at the end of the entrance animation). We therefore strip it on every focus
    // change until the user actually navigates with the keyboard.
    private bool _showKeyboardFocusVisuals;

    // Windows 11 22H2 and later: a normal (not layered) window, so Windows draws the chosen window background (Settings >
    // Appearance: Mica, Mica Alt, Acrylic or solid) behind the flyout, the same as behind the mixer and the settings.
    // Windows only draws these behind windows that aren't layered; a layered flyout gets the older acrylic blur instead.
    private readonly bool _usesSystemBackdrop = WindowBackdropHelper.IsSupported;

    public FlyoutWindow(IFlyoutViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = _viewModel;

        InitializeComponent();

        if (_usesSystemBackdrop)
        {
            // Before the window handle exists (Initialize): it can't change afterwards.
            AllowsTransparency = false;
            App.Settings.WindowBackdropChanged += (_, __) => EnableAcrylicIfApplicable(WindowsTaskbar.Current);
        }

        AddHandler(Keyboard.GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler((_, __) => SuppressFocusVisualIfMouseOpened()), true);
        AddHandler(Keyboard.PreviewKeyDownEvent, new KeyEventHandler(OnPreviewKeyDownForFocusVisuals), true);
        Activated += (_, __) => SuppressFocusVisualIfMouseOpened();

        _viewModel.StateChanged += OnStateChanged;
        _viewModel.WindowSizeInvalidated += OnWindowsSizeInvalidated;
        SourceInitialized += (_, __) =>
        {
            this.Cloak();
            this.SetRoundedCornersIfApplicable(App.Settings.VisualStyle == VisualStyle.Modern);
        };
        // The flyout lives as long as the app: follow Settings > Appearance > Style (round corners only in the Windows 11 style).
        App.Settings.VisualStyleChanged += (_, style) => this.SetRoundedCornersIfApplicable(style == VisualStyle.Modern);
        Themes.Manager.Current.ThemeChanged += () => EnableAcrylicIfApplicable(WindowsTaskbar.Current);

        // The layer behind the app/device popup shows the flyout blurred: blur a picture of it once per popup.
        LightDismissBorder.IsVisibleChanged += (_, e) =>
        {
            if ((bool)e.NewValue)
            {
                BlurredSnapshot.Apply(BaseVisual, LightDismissSnapshot, (double)FindResource("WindowBlurRadius"));
            }
            else
            {
                LightDismissSnapshot.Background = null;
            }
        };

        // An app dragged onto another device moves there (AppDragDrop): speakers' apps between the speakers, microphones'
        // apps between the microphones. Expanded only: collapsed, the window shows just the default devices.
        _appDrag = new AppDragDrop(this, "FlyoutWindow", BaseVisual, DragLayer, DragGhost,
            _viewModel.MoveApp, dragging => _viewModel.IsDraggingApp = dragging, DevicesList, RecordingDevicesList);
    }

    private readonly AppDragDrop _appDrag;
    AppDragDrop IAppDragHost.AppDrag => _appDrag;

    public void Initialize()
    {
        Show();
        Hide();
        // Prevent showing up in Alt+Tab.
        this.ApplyExtendedWindowStyle(WINDOW_EX_STYLE.WS_EX_TOOLWINDOW);

        _viewModel.ChangeState(FlyoutViewState.Hidden);
    }

    private void OnStateChanged(object sender, object e)
    {
        switch (_viewModel.State)
        {
            case FlyoutViewState.Opening:
                var taskbar = WindowsTaskbar.Current;
                // Demo screenshots open the flyout with a hotkey; they shouldn't show the keyboard focus.
                _showKeyboardFocusVisuals = _viewModel.LastInput == InputType.Keyboard && !DataModel.Audio.Demo.DemoAudio.IsEnabled;

                Show();
                EnableAcrylicIfApplicable(taskbar);
                var prevDpi = this.DpiX();
                PositionWindowRelativeToTaskbar(taskbar);
                // Account for DPI changing due to SetWindowPos
                if (this.DpiX() != prevDpi)
                    PositionWindowRelativeToTaskbar(taskbar);

                // Focus the first device if available.
                DevicesList.FindVisualChild<DeviceView>()?.FocusAndRemoveFocusVisual();

                // Prevent showing stale adnorners.
                this.WaitForKeyboardVisuals(() =>
                {
                    WindowAnimationLibrary.BeginFlyoutEntranceAnimation(this, taskbar, () =>
                    {
                        _viewModel.ChangeState(FlyoutViewState.Open);
                    });
                });
                break;

            case FlyoutViewState.Closing_Stage1:
                DevicesList.FindVisualChild<DeviceView>()?.FocusAndRemoveFocusVisual();
            
                if (_viewModel.IsExpandingOrCollapsing)
                {
                    WindowAnimationLibrary.BeginFlyoutExitanimation(this, () =>
                    {
                        this.Cloak();
                        AccentPolicyLibrary.DisableAcrylic(this);
            
                        // Go directly to ViewState.Hidden to avoid the stage 2 hide delay (debounce for tray clicks),
                        // we want to show again immediately.
                        _viewModel.ChangeState(FlyoutViewState.Hidden);
                    });
                }
                else
                {
                    // No animation for normal exit.
                    this.Cloak();
                    AccentPolicyLibrary.DisableAcrylic(this);
            
                    // Prevent de-queueing partially on show and showing stale adnorners.
                    this.WaitForKeyboardVisuals(() =>
                    {
                        Hide();
                        _viewModel.ChangeState(FlyoutViewState.Closing_Stage2);
                    });
                }
                break;
        }
    }

    private void OnPreviewKeyDownForFocusVisuals(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Tab:
            case Key.Up:
            case Key.Down:
            case Key.Left:
            case Key.Right:
            case Key.Home:
            case Key.End:
            case Key.PageUp:
            case Key.PageDown:
            case Key.Space:
            case Key.Enter:
                // The user is driving the flyout from the keyboard: let WPF show focus as usual from now on.
                _showKeyboardFocusVisuals = true;
                break;
        }
    }

    private void SuppressFocusVisualIfMouseOpened()
    {
        if (_showKeyboardFocusVisuals)
        {
            return;
        }

        RemoveFocusVisualFromFocusedElement();
        // WPF may (re)create the rectangle later in the same focus/activation cycle; sweep again once it settles.
        Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(RemoveFocusVisualFromFocusedElement));
        Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(RemoveFocusVisualFromFocusedElement));
    }

    private void RemoveFocusVisualFromFocusedElement()
    {
        if (_showKeyboardFocusVisuals || Keyboard.FocusedElement is not UIElement focused)
        {
            return;
        }

        var adornerLayer = AdornerLayer.GetAdornerLayer(focused);
        var adorners = adornerLayer?.GetAdorners(focused);
        if (adorners == null)
        {
            return;
        }

        foreach (var adorner in adorners)
        {
            adornerLayer.Remove(adorner);
        }
    }

    private void OnWindowsSizeInvalidated(object sender, object e)
    {
        // Avoid doing extra work in the background, only update the window when we're actually visible.
        switch (_viewModel.State)
        {
            case FlyoutViewState.Open:
            case FlyoutViewState.Opening:
                PositionWindowRelativeToTaskbar(WindowsTaskbar.Current);
                break;
        }
    }

    private void PositionWindowRelativeToTaskbar(WindowsTaskbar.State taskbar)
    {
        // We're not ready if we don't have a taskbar and monitor. (e.g. RDP transition)
        if (taskbar.ContainingScreen == null)
        {
            return;
        }

        // Force layout so we can be sure lists have created/removed containers.
        UpdateLayout();
        LayoutRoot.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

        // Working area accounts for normal taskbar and docked windows.
        var adjustedWorkingAreaRight = taskbar.ContainingScreen.WorkingArea.Right;
        var adjustedWorkingAreaLeft = taskbar.ContainingScreen.WorkingArea.Left;
        var adjustedWorkingAreaTop = taskbar.ContainingScreen.WorkingArea.Top;
        var adjustedWorkingAreaBottom = taskbar.ContainingScreen.WorkingArea.Bottom;

        // Taskbar won't carve space out for itself if it's configured to auto-hide, so manually
        // adjust the working area to compensate. This is only done if the working area edge
        // reaches into Taskbar space. This accounts for 0..n docked windows that may not
        // push the working area out far enough.

        if (taskbar.IsAutoHideEnabled)
        {
            switch (taskbar.Location)
            {
                case WindowsTaskbar.Position.Left:
                    if (taskbar.ContainingScreen.WorkingArea.Left < taskbar.Size.Right)
                    {
                        adjustedWorkingAreaLeft = taskbar.Size.Right;
                    }
                    break;
                case WindowsTaskbar.Position.Right:
                    if (taskbar.ContainingScreen.WorkingArea.Right > taskbar.Size.Left)
                    {
                        adjustedWorkingAreaRight = taskbar.Size.Left;
                    }
                    break;
                case WindowsTaskbar.Position.Top:
                    if (taskbar.ContainingScreen.WorkingArea.Top < taskbar.Size.Bottom)
                    {
                        adjustedWorkingAreaTop = taskbar.Size.Bottom;
                    }
                    break;
                case WindowsTaskbar.Position.Bottom:
                    if (taskbar.ContainingScreen.WorkingArea.Bottom > taskbar.Size.Top)
                    {
                        adjustedWorkingAreaBottom = taskbar.Size.Top;
                    }
                    break;
            }
        }

        // Read the width from the layout density resource rather than Width: resizing the HWND below can leave a stale
        // local Width behind, and the density (and therefore the width) can change while the flyout is hidden.
        // With the microphones in a column of their own the window is two columns wide.
        var columnWidth = TryFindResource("Mutable_FlyoutWidth") is double densityWidth ? densityWidth : Width;
        var flyoutWidth = columnWidth * (_viewModel.IsSplitLayout ? 2 : 1) * this.DpiX();
        var flyoutHeight = (LayoutRoot.DesiredSize.Height) * this.DpiY();

        double yOffset = 0;
        double xOffset = 0;
        if(Environment.OSVersion.IsAtLeast(OSVersions.Windows11))
        {
            xOffset += 12 * this.DpiX();
            yOffset += 12 * this.DpiY();
        }

        var workingAreaHeight = Math.Abs(adjustedWorkingAreaTop - adjustedWorkingAreaBottom) - (yOffset * 2);
        if (flyoutHeight > workingAreaHeight)
        {
            flyoutHeight = workingAreaHeight;
        }

        double top = 0;
        double left = 0;
        switch (taskbar.Location)
        {
            case WindowsTaskbar.Position.Left:
                top = adjustedWorkingAreaBottom - flyoutHeight;
                left = adjustedWorkingAreaLeft;
                break;
            case WindowsTaskbar.Position.Right:
                top = adjustedWorkingAreaBottom - flyoutHeight;
                left = adjustedWorkingAreaRight - flyoutWidth;
                break;
            case WindowsTaskbar.Position.Top:
                top = adjustedWorkingAreaTop + xOffset;
                left = FlowDirection == FlowDirection.LeftToRight ? adjustedWorkingAreaRight - flyoutWidth - xOffset : adjustedWorkingAreaLeft + xOffset;
                break;
            case WindowsTaskbar.Position.Bottom:
                top = adjustedWorkingAreaBottom - flyoutHeight - yOffset;
                left = FlowDirection == FlowDirection.LeftToRight ? adjustedWorkingAreaRight - flyoutWidth - xOffset : adjustedWorkingAreaLeft + xOffset;
                break;
        }
        this.SetWindowPos(top, left, flyoutHeight, flyoutWidth);
        _viewModel.UpdateWindowPos(top, left, flyoutHeight, flyoutWidth);
    }

    private void EnableAcrylicIfApplicable(WindowsTaskbar.State taskbar)
    {
        if (_usesSystemBackdrop)
        {
            // Hidden, the window is cloaked, so the material can stay on.
            WindowBackdropHelper.Apply(this, App.Settings.WindowBackdrop);
            return;
        }

        // Note: Enable when in Opening as well as Open in case we get a theme change during a show cycle.
        if (_viewModel.State == FlyoutViewState.Opening || _viewModel.State == FlyoutViewState.Open)
        {
            AccentPolicyLibrary.EnableAcrylic(this, Themes.Manager.ResolveRef(this, "AcrylicColor_Flyout"), GetAccentFlags(taskbar));
        }
        else
        {
            // Disable to avoid visual issues like showing a pane of acrylic while we're Hidden+cloaked.
            AccentPolicyLibrary.DisableAcrylic(this);
        }
    }

    private static User32.AccentFlags GetAccentFlags(WindowsTaskbar.State taskbar)
    {
        if (Environment.OSVersion.IsAtLeast(OSVersions.Windows11))
        {
            return User32.AccentFlags.DrawAllBorders;
        }

        return taskbar.Location switch
        {
            WindowsTaskbar.Position.Left => User32.AccentFlags.DrawRightBorder | User32.AccentFlags.DrawTopBorder,
            WindowsTaskbar.Position.Right => User32.AccentFlags.DrawLeftBorder | User32.AccentFlags.DrawTopBorder,
            WindowsTaskbar.Position.Top => User32.AccentFlags.DrawLeftBorder | User32.AccentFlags.DrawBottomBorder,
            WindowsTaskbar.Position.Bottom => User32.AccentFlags.DrawTopBorder | User32.AccentFlags.DrawLeftBorder,
            _ => User32.AccentFlags.None,
        };
    }
}
