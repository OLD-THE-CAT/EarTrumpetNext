using EarTrumpet.Extensions;
using EarTrumpet.UI.Helpers;
using EarTrumpet.UI.ViewModels;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace EarTrumpet.UI.Views;

public partial class AppItemView : UserControl
{
    private IAppItemViewModel App => (IAppItemViewModel)DataContext;

    // Pressed on the icon or the empty part of the row (not the slider) and not moved far enough yet to drag.
    private Point? _dragStart;
    private Point _dragGrabOffset;

    public AppItemView()
    {
        InitializeComponent();

        PreviewMouseRightButtonUp += (_, __) => OpenPopup();
        PreviewMouseLeftButtonDown += OnPreviewMouseLeftButtonDown;
        PreviewMouseMove += OnPreviewMouseMove;
        PreviewMouseLeftButtonUp += (_, __) => _dragStart = null;
        Loaded += (_, __) =>
        {
            var container = this.FindVisualParent<ListViewItem>();
            if (container != null)
            {
                container.PreviewKeyDown += OnPreviewKeyDown;
            }
        };
    }

    // In the mixer and the volume window an app can be dragged onto another device to move it there (AppDragDrop). The
    // drag starts once the mouse moves a few pixels with the button held, so a plain click on the icon still mutes the
    // app. Not from the slider, which the mouse keeps moving; not with touch or a pen, which drag the slider and scroll;
    // not when no other device of the app's list is shown (the volume window collapsed).
    private void OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragStart = null;
        if (e.StylusDevice == null && App != null && App.IsMovable && !AppSlider.IsMouseOver &&
            Window.GetWindow(this) is IAppDragHost host && host.AppDrag.CanDrag(this))
        {
            _dragStart = e.GetPosition(this);

            // Where the icon was taken: it follows the pointer from there. Taken elsewhere in the row: by its middle.
            var onIcon = e.GetPosition(IconRoot);
            _dragGrabOffset = onIcon.X >= 0 && onIcon.Y >= 0 && onIcon.X < IconRoot.ActualWidth && onIcon.Y < IconRoot.ActualHeight
                ? onIcon
                : new Point(IconRoot.ActualWidth / 2, IconRoot.ActualHeight / 2);
        }
    }

    private void OnPreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (_dragStart is not Point start)
        {
            return;
        }

        if (e.LeftButton != MouseButtonState.Pressed || e.StylusDevice != null)
        {
            _dragStart = null;
            return;
        }

        var moved = e.GetPosition(this) - start;
        if (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        _dragStart = null;
        if (Window.GetWindow(this) is IAppDragHost host && App != null)
        {
            e.Handled = true;
            host.AppDrag.Drag(this, App, IconRoot, _dragGrabOffset);
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control)
        {
            switch (e.Key)
            {
                case Key.Right:
                case Key.OemPlus:
                    App.Volume += 10;
                    e.Handled = true;
                    break;
                case Key.Left:
                case Key.OemMinus:
                    App.Volume -= 10;
                    e.Handled = true;
                    break;
            }

            return;
        }

        switch (e.Key)
        {
            case Key.M:
            case Key.OemPeriod:
                App.IsMuted = !App.IsMuted;
                e.Handled = true;
                break;
            case Key.Right:
            case Key.OemPlus:
                App.Volume++;
                e.Handled = true;
                break;
            case Key.Left:
            case Key.OemMinus:
                App.Volume--;
                e.Handled = true;
                break;
            case Key.Space:
                OpenPopup();
                e.Handled = true;
                break;
        }
    }

    private void OpenPopup()
    {
        var viewModel = Window.GetWindow(this).DataContext as IPopupHostViewModel;
        if (viewModel != null && App != null && !App.IsExpanded)
        {
            viewModel.OpenPopup(App, this);
        }
    }
}
