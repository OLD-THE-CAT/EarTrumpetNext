using EarTrumpet.Extensions;
using EarTrumpet.UI.ViewModels;
using EarTrumpet.UI.Views;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace EarTrumpet.UI.Helpers;

// A window whose apps can be dragged to another device (AppItemView starts the drag through it).
internal interface IAppDragHost
{
    AppDragDrop AppDrag { get; }
}

// Drag and drop of apps between devices, in the mixer (FullWindow) and the volume window (FlyoutWindow). An app taken by
// its icon or the empty part of its row (AppItemView) and dropped on another device moves there, the same as picking that
// device in the app's Move menu. Its icon follows the pointer (a picture of it on the window's drag layer) and the device
// under the pointer is highlighted (DeviceView.IsDropTarget). An app moves only between the devices of its own list:
// speakers to speakers, microphones to microphones. Anything else dragged into the window (a file from Explorer) is
// refused.
internal sealed class AppDragDrop
{
    private const string AppDragFormat = "EarTrumpet.App";
    private const double ScrollMargin = 40;
    private const double ScrollStep = 20;

    private readonly string _traceName;
    private readonly ScrollViewer _scrollViewer;
    private readonly Canvas _layer;
    private readonly Rectangle _ghost;
    private readonly ItemsControl[] _lists;
    private readonly Action<IAppItemViewModel, DeviceViewModel> _move;
    private readonly Action<bool> _setDragging;

    private IAppItemViewModel _app;
    private DeviceView _source;
    private ItemsControl _sourceList;
    private DeviceView _target;
    private DeviceView _droppedOn;
    private Point _grabOffset;

    // window: takes the drag (AllowDrop is inherited, so the whole window does). scrollViewer: the device lists scroll in
    // it; a drop outside its visible part is refused, and holding the app near its edge scrolls. layer, ghost: the
    // picture of the app's icon that follows the pointer. move: what a drop does. setDragging: told when a drag starts
    // and ends (Esc then only cancels the drag). lists: the device lists; an app moves within its own list only.
    public AppDragDrop(Window window, string traceName, ScrollViewer scrollViewer, Canvas layer, Rectangle ghost,
        Action<IAppItemViewModel, DeviceViewModel> move, Action<bool> setDragging, params ItemsControl[] lists)
    {
        _traceName = traceName;
        _scrollViewer = scrollViewer;
        _layer = layer;
        _ghost = ghost;
        _move = move;
        _setDragging = setDragging;
        _lists = lists;

        window.AllowDrop = true;
        window.DragEnter += OnDragOver;
        window.DragOver += OnDragOver;
        window.DragLeave += OnDragLeave;
        window.Drop += OnDrop;
    }

    // An app of this row can be dragged when another device of its list is shown to drop it on. The volume window,
    // collapsed, shows only the default device: it is expanded first.
    public bool CanDrag(AppItemView row)
    {
        var source = row.FindVisualParent<DeviceView>();
        var list = source == null ? null : FindList(source);
        return list != null && DeviceViews(list).Any(view => view != source && view.Device != null);
    }

    public void Drag(AppItemView row, IAppItemViewModel app, FrameworkElement icon, Point grabOffset)
    {
        var source = row.FindVisualParent<DeviceView>();
        var list = source == null ? null : FindList(source);
        if (_app != null || list == null)
        {
            return;
        }

        Trace.WriteLine($"{_traceName} DragApp {app.ExeName} from {source.Device?.DisplayName}");
        _app = app;
        _source = source;
        _sourceList = list;
        _grabOffset = grabOffset;
        _droppedOn = null;
        _setDragging(true);

        _ghost.Width = icon.ActualWidth;
        _ghost.Height = icon.ActualHeight;
        _ghost.Fill = new VisualBrush(icon);

        // The row of the app being moved stays in place, faded, until it is dropped.
        var rowOpacity = row.Opacity;
        row.Opacity = 0.4;

        try
        {
            // Let go of the icon (it is the mute button): releasing the mouse at the end of the drag must not mute the app.
            Mouse.Capture(null);
            DragDrop.DoDragDrop(row, new DataObject(AppDragFormat, app.Id), DragDropEffects.Move);
        }
        finally
        {
            SetTarget(null);
            _ghost.Visibility = Visibility.Collapsed;
            _ghost.Fill = null;
            row.Opacity = rowOpacity;
            _app = null;
            _source = null;
            _sourceList = null;
            _setDragging(false);
        }

        // Moved once the drag is over: the move takes the app's row out of the list, and the drag started in that row.
        var device = _droppedOn?.Device;
        _droppedOn = null;
        if (device != null)
        {
            row.Dispatcher.BeginInvoke(() => _move(app, device));
        }
        else
        {
            Trace.WriteLine($"{_traceName} DragApp {app.ExeName} cancelled");
        }
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        var target = GetTarget(e);
        SetTarget(target);
        e.Effects = target != null ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;

        if (_app != null)
        {
            var position = e.GetPosition(_layer);
            Canvas.SetLeft(_ghost, position.X - _grabOffset.X);
            Canvas.SetTop(_ghost, position.Y - _grabOffset.Y);
            _ghost.Visibility = Visibility.Visible;
            ScrollWhileDragging(e);
        }
    }

    // Also raised when the pointer goes from one element of the window to another: DragEnter on the next one follows at once.
    private void OnDragLeave(object sender, DragEventArgs e)
    {
        SetTarget(null);
        _ghost.Visibility = Visibility.Collapsed;
        e.Handled = true;
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        _droppedOn = GetTarget(e);
        SetTarget(null);
        e.Effects = _droppedOn != null ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    // The device the dragged app would move to: the device of the app's list under the pointer, if it isn't the app's own.
    private DeviceView GetTarget(DragEventArgs e)
    {
        if (_app == null || _sourceList == null || !e.Data.GetDataPresent(AppDragFormat))
        {
            return null;
        }

        var inView = e.GetPosition(_scrollViewer);
        if (inView.X < 0 || inView.Y < 0 || inView.X >= _scrollViewer.ViewportWidth || inView.Y >= _scrollViewer.ViewportHeight)
        {
            return null;
        }

        foreach (var view in DeviceViews(_sourceList))
        {
            var position = e.GetPosition(view);
            if (position.X >= 0 && position.Y >= 0 && position.X < view.ActualWidth && position.Y < view.ActualHeight)
            {
                return view != _source && view.Device != null ? view : null;
            }
        }
        return null;
    }

    private void SetTarget(DeviceView target)
    {
        if (_target != target)
        {
            if (_target != null)
            {
                _target.IsDropTarget = false;
            }

            _target = target;
            if (_target != null)
            {
                _target.IsDropTarget = true;
            }
        }
    }

    // With many devices the list scrolls (the mixer sideways, a tall volume window down): holding the app near the edge
    // of the visible part brings the hidden devices in.
    private void ScrollWhileDragging(DragEventArgs e)
    {
        var position = e.GetPosition(_scrollViewer);
        if (position.X < 0 || position.Y < 0 || position.X >= _scrollViewer.ViewportWidth || position.Y >= _scrollViewer.ViewportHeight)
        {
            return;
        }

        if (_scrollViewer.ScrollableWidth > 0)
        {
            if (position.X < ScrollMargin)
            {
                _scrollViewer.ScrollToHorizontalOffset(Math.Max(0, _scrollViewer.HorizontalOffset - ScrollStep));
            }
            else if (position.X > _scrollViewer.ViewportWidth - ScrollMargin)
            {
                _scrollViewer.ScrollToHorizontalOffset(Math.Min(_scrollViewer.ScrollableWidth, _scrollViewer.HorizontalOffset + ScrollStep));
            }
        }

        if (_scrollViewer.ScrollableHeight > 0)
        {
            if (position.Y < ScrollMargin)
            {
                _scrollViewer.ScrollToVerticalOffset(Math.Max(0, _scrollViewer.VerticalOffset - ScrollStep));
            }
            else if (position.Y > _scrollViewer.ViewportHeight - ScrollMargin)
            {
                _scrollViewer.ScrollToVerticalOffset(Math.Min(_scrollViewer.ScrollableHeight, _scrollViewer.VerticalOffset + ScrollStep));
            }
        }
    }

    private ItemsControl FindList(DeviceView view) => _lists.FirstOrDefault(list => DeviceViews(list).Contains(view));

    // The device cards of a list: each item's container (ContentPresenter) holds the DeviceView of its data template.
    private static IEnumerable<DeviceView> DeviceViews(ItemsControl list)
    {
        for (var i = 0; i < list.Items.Count; i++)
        {
            if (list.ItemContainerGenerator.ContainerFromIndex(i) is ContentPresenter container &&
                VisualTreeHelper.GetChildrenCount(container) > 0 &&
                VisualTreeHelper.GetChild(container, 0) is DeviceView view)
            {
                yield return view;
            }
        }
    }
}
