using EarTrumpet.UI.Helpers;
using EarTrumpet.Interop.Helpers;
using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace EarTrumpet.UI.ViewModels;

public class FlyoutViewModel : BindableBase, IPopupHostViewModel, IFlyoutViewModel
{
    public event EventHandler<object> WindowSizeInvalidated;
    public event EventHandler<object> StateChanged;

    public ModalDialogViewModel Dialog { get; }
    public bool IsExpanded { get; private set; }
    public bool IsExpandingOrCollapsing { get; private set; }
    public bool CanExpand => CountShownDevices(_mainViewModel) > 1 || CountShownDevices(_recordingViewModel) > 1;
    public string DeviceNameText => Devices.Count > 0 ? Devices[0].DisplayName : null;
    public FlyoutViewState State { get; private set; }
    public ObservableCollection<DeviceViewModel> Devices { get; private set; }

    // Microphones (Settings > Community settings > Show microphones): a section of their own under the playback devices.
    // Collapsed it holds the default recording device, expanded all of them, like the playback list.
    public ObservableCollection<DeviceViewModel> RecordingDevices { get; } = [];
    public bool HasRecordingDevices => RecordingDevices.Count > 0;

    // Settings > Community settings > Microphones in a separate column: the microphones get a column of their own to
    // the right of the playback devices instead of a section under them.
    public bool IsSplitLayout => _settings.ShowRecordingDevicesInSeparateColumn && HasRecordingDevices;
    public ICommand ExpandCollapse { get; private set; }
    public InputType LastInput { get; private set; }
    public ICommand DisplaySettingsChanged { get; }

    private readonly DeviceCollectionViewModel _mainViewModel;
    private readonly DispatcherTimer _deBounceTimer;
    private readonly Dispatcher _currentDispatcher = Dispatcher.CurrentDispatcher;
    private readonly Action _returnFocusToTray;
    private readonly AppSettings _settings;
    private readonly Func<DeviceCollectionViewModel> _getRecordingViewModel;
    private DeviceCollectionViewModel _recordingViewModel;
    private bool _closedDuringOpen;
    private MouseHook _mh;
    private Rect _winRect;

    public FlyoutViewModel(DeviceCollectionViewModel mainViewModel, Action returnFocusToTray, AppSettings settings, Func<DeviceCollectionViewModel> getRecordingViewModel = null)
    {
        _getRecordingViewModel = getRecordingViewModel;
        _settings = settings;
        IsExpanded = _settings.IsExpanded;
        Dialog = new ModalDialogViewModel();
        Devices = [];
        _returnFocusToTray = returnFocusToTray;
        _mainViewModel = mainViewModel;
        _mainViewModel.DefaultChanged += OnDefaultPlaybackDeviceChanged;
        _mainViewModel.AllDevices.CollectionChanged += AllDevices_CollectionChanged;
        AllDevices_CollectionChanged(null, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));

        // This timer is used to enable clicking on the tray icon while the flyout is open, and not causing a
        // rapid hide and show cycle.  This time represents the minimum time between which the flyout may be opened.
        _deBounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        _deBounceTimer.Tick += OnDeBounceTimerTick;

        ExpandCollapse = new RelayCommand(() =>
        {
            IsExpandingOrCollapsing = true;
            BeginClose(LastInput);
        });
        DisplaySettingsChanged = new RelayCommand(() => BeginClose(InputType.Command));

        _mh = new MouseHook();
        _mh.MouseWheelEvent += OnMouseWheelEvent;

        _settings.ShowRecordingDevicesChanged += (_, __) => _currentDispatcher.BeginInvoke((Action)UpdateRecordingSection);
        UpdateRecordingSection();

        _settings.HiddenFlyoutItemsChanged += (_, __) => _currentDispatcher.BeginInvoke((Action)OnHiddenFlyoutItemsChanged);
        _settings.ShowRecordingDevicesInSeparateColumnChanged += (_, __) => _currentDispatcher.BeginInvoke((Action)(() =>
        {
            RaisePropertyChanged(nameof(IsSplitLayout));
            InvalidateWindowSize();
        }));
    }

    // A device hidden from the flyout (Settings > Hidden items) is left out of the expanded list, except while it
    // is the default device: the flyout always shows the default device, so it never ends up empty.
    private bool IsHiddenInFlyout(DeviceViewModel device, DeviceViewModel defaultDevice) =>
        device.Id != defaultDevice?.Id && _settings.IsHiddenInFlyout(device.Id);

    private int CountShownDevices(DeviceCollectionViewModel collection) =>
        collection == null ? 0 : collection.AllDevices.Count(device => !IsHiddenInFlyout(device, collection.Default));

    private void OnHiddenFlyoutItemsChanged()
    {
        foreach (var device in _mainViewModel.AllDevices)
        {
            device.RefreshFlyoutApps();
        }

        // Re-adds or removes playback devices and puts the default one back at the bottom.
        OnDefaultPlaybackDeviceChanged(null, _mainViewModel.Default);
        RebuildRecordingDevices();
    }

    // Expanded: every playback device that is not hidden, without changing the order of the ones already shown.
    private void ApplyHiddenPlaybackDevices()
    {
        if (!IsExpanded)
        {
            return;
        }

        var defaultDevice = _mainViewModel.Default;
        for (var i = Devices.Count - 1; i >= 0; i--)
        {
            if (IsHiddenInFlyout(Devices[i], defaultDevice))
            {
                Devices[i].Apps.CollectionChanged -= Apps_CollectionChanged;
                Devices.RemoveAt(i);
            }
        }

        foreach (var device in _mainViewModel.AllDevices)
        {
            if (!Devices.Contains(device) && !IsHiddenInFlyout(device, defaultDevice))
            {
                device.Apps.CollectionChanged += Apps_CollectionChanged;
                Devices.Insert(0, device);
            }
        }
    }

    public void UpdateWindowPos(double top, double left, double height, double width)
    {
        _winRect = new Rect(left, top, width, height);
    }

    private void OnDeBounceTimerTick(object sender, EventArgs e)
    {
        Debug.Assert(State == FlyoutViewState.Closing_Stage2);
        _deBounceTimer.IsEnabled = false;
        ChangeState(FlyoutViewState.Hidden);
    }

    private void AddDevice(DeviceViewModel device)
    {
        if ((IsExpanded || Devices.Count == 0) && !IsHiddenInFlyout(device, _mainViewModel.Default))
        {
            device.Apps.CollectionChanged += Apps_CollectionChanged;
            Devices.Insert(0, device);
        }
    }

    private void Apps_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Remove:
                if (Dialog.Focused is FocusedAppItemViewModel &&
                    (IAppItemViewModel)e.OldItems[0] == ((FocusedAppItemViewModel)Dialog.Focused)?.App)
                {
                    Dialog.IsVisible = false;
                }
                break;
        }

        InvalidateWindowSize();
    }

    private void RemoveDevice(string id)
    {
        var existing = Devices.FirstOrDefault(d => d.Id == id);
        if (existing != null)
        {
            existing.Apps.CollectionChanged -= Apps_CollectionChanged;
            Devices.Remove(existing);
        }
    }

    private void AllDevices_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                AddDevice((DeviceViewModel)e.NewItems[0]);
                break;

            case NotifyCollectionChangedAction.Remove:
                RemoveDevice(((DeviceViewModel)e.OldItems[0]).Id);
                break;

            case NotifyCollectionChangedAction.Reset:
                for (var i = Devices.Count - 1; i >= 0; i--)
                {
                    RemoveDevice(Devices[i].Id);
                }

                foreach (var device in _mainViewModel.AllDevices)
                {
                    AddDevice(device);
                }

                OnDefaultPlaybackDeviceChanged(null, _mainViewModel.Default);
                break;

            default:
                throw new NotImplementedException();
        }

        UpdateTextVisibility();
        RaiseDevicesChanged();
    }

    private void RaiseDevicesChanged()
    {
        RaisePropertyChanged(nameof(IsExpanded));
        RaisePropertyChanged(nameof(CanExpand));
        RaisePropertyChanged(nameof(DeviceNameText));
        InvalidateWindowSize();
    }

    private void OnDefaultPlaybackDeviceChanged(object sender, DeviceViewModel e)
    {
        // No longer any devices.
        if (e == null)
        {
            return;
        }

        // A hidden device that just became the default is shown, one that stopped being the default is hidden.
        ApplyHiddenPlaybackDevices();

        var foundDevice = Devices.FirstOrDefault(d => d.Id == e.Id);
        if (foundDevice != null)
        {
            // Push to bottom.
            Devices.Move(Devices.IndexOf(foundDevice), Devices.Count - 1);
        }
        else
        {
            var foundAllDevice = _mainViewModel.AllDevices.FirstOrDefault(d => d.Id == e.Id);
            if (foundAllDevice != null)
            {
                // We found the device in AllDevices which was not in Devices.
                // Thus: We are collapsed and can dump the single device in Devices:
                foreach (var device in Devices)
                {
                    device.Apps.CollectionChanged -= Apps_CollectionChanged;
                }
                Devices.Clear();
                foundAllDevice.Apps.CollectionChanged += Apps_CollectionChanged;
                Devices.Add(foundAllDevice);
            }
        }
        UpdateTextVisibility();
        RaiseDevicesChanged();
    }

    private void UpdateTextVisibility()
    {
        // Show display name on only the "top" device, which handles Expanded and Collapsed.
        for (var i = 0; i < Devices.Count; i++)
        {
            Devices[i].IsDisplayNameVisible = i > 0;
        }
    }

    public void DoExpandCollapse()
    {
        IsExpanded = !IsExpanded;
        _settings.IsExpanded = IsExpanded;
        if (IsExpanded)
        {
            // Add any that aren't existing (and aren't hidden).
            ApplyHiddenPlaybackDevices();
        }
        else
        {
            // Remove all but the default.
            for (var i = Devices.Count - 1; i >= 0; i--)
            {
                var device = Devices[i];
                if (device.Id != _mainViewModel.Default?.Id)
                {
                    device.Apps.CollectionChanged -= Apps_CollectionChanged;
                    Devices.Remove(device);
                }
            }
        }

        RebuildRecordingDevices();
        UpdateTextVisibility();
        RaiseDevicesChanged();
    }

    private bool IsRecordingItem(object vm)
    {
        if (_recordingViewModel == null)
        {
            return false;
        }

        var device = vm switch
        {
            DeviceViewModel d => d,
            IAppItemViewModel app => app.Parent as DeviceViewModel,
            _ => null,
        };
        return device != null && _recordingViewModel.AllDevices.Contains(device);
    }

    private void UpdateRecordingSection()
    {
        var show = _settings.ShowRecordingDevices && _getRecordingViewModel != null;
        if (show && _recordingViewModel == null)
        {
            _recordingViewModel = _getRecordingViewModel();
            _recordingViewModel.AllDevices.CollectionChanged += RecordingDevices_CollectionChanged;
            _recordingViewModel.DefaultChanged += OnDefaultRecordingDeviceChanged;
            if (State == FlyoutViewState.Open)
            {
                _recordingViewModel.OnTrayFlyoutShown();
            }
        }
        else if (!show && _recordingViewModel != null)
        {
            _recordingViewModel.OnTrayFlyoutHidden();
            _recordingViewModel.AllDevices.CollectionChanged -= RecordingDevices_CollectionChanged;
            _recordingViewModel.DefaultChanged -= OnDefaultRecordingDeviceChanged;
            _recordingViewModel = null;
        }

        RebuildRecordingDevices();
    }

    private void RecordingDevices_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e) => RebuildRecordingDevices();

    private void OnDefaultRecordingDeviceChanged(object sender, DeviceViewModel e) => RebuildRecordingDevices();

    private void RebuildRecordingDevices()
    {
        foreach (var device in RecordingDevices)
        {
            device.Apps.CollectionChanged -= Apps_CollectionChanged;
        }
        RecordingDevices.Clear();

        if (_recordingViewModel != null)
        {
            var defaultDevice = _recordingViewModel.Default;
            var devices = IsExpanded
                ? _recordingViewModel.AllDevices.Where(d => !IsHiddenInFlyout(d, defaultDevice)).OrderBy(d => d == defaultDevice ? 0 : 1).ToList()
                : _recordingViewModel.AllDevices.Where(d => d == defaultDevice).ToList();
            foreach (var device in devices)
            {
                // The microphones' apps were not listed while the section was off, so their filter may be out of date.
                device.RefreshFlyoutApps();
                device.IsDisplayNameVisible = true;
                device.Apps.CollectionChanged += Apps_CollectionChanged;
                RecordingDevices.Add(device);
            }
        }

        RaisePropertyChanged(nameof(HasRecordingDevices));
        RaisePropertyChanged(nameof(IsSplitLayout));
        RaisePropertyChanged(nameof(CanExpand));
        InvalidateWindowSize();
    }

    private void InvalidateWindowSize()
    {
        // We must be async because otherwise SetWindowPos will pump messages before the UI has updated.
        _currentDispatcher.BeginInvoke((Action)(() =>
        {
            WindowSizeInvalidated?.Invoke(this, null);
        }));
    }

    public void ChangeState(FlyoutViewState state)
    {
        Trace.WriteLine($"FlyoutViewModel ChangeState {state}");
        ValidateStateChange(state);
        State = state;
        StateChanged?.Invoke(this, null);

        switch (State)
        {
            case FlyoutViewState.Open:
                _mainViewModel.OnTrayFlyoutShown();
                _recordingViewModel?.OnTrayFlyoutShown();

                if (_closedDuringOpen)
                {
                    _closedDuringOpen = false;
                    BeginClose(InputType.Command);
                }
                break;
            case FlyoutViewState.Closing_Stage1:
                _mainViewModel.OnTrayFlyoutHidden();
                _recordingViewModel?.OnTrayFlyoutHidden();
                Dialog.IsVisible = false;

                if (LastInput == InputType.Keyboard && !IsExpandingOrCollapsing)
                {
                    _returnFocusToTray.Invoke();
                }
                break;
            case FlyoutViewState.Closing_Stage2:
                _deBounceTimer.Start();
                break;
            case FlyoutViewState.Hidden:
                if (IsExpandingOrCollapsing)
                {
                    IsExpandingOrCollapsing = false;
                    DoExpandCollapse();
                    BeginOpen(LastInput);
                }
                break;
        }
    }

    private void ValidateStateChange(FlyoutViewState newState)
    {
        var oldState = State;
        var isValidStateTransition =
            (oldState == FlyoutViewState.NotLoaded && newState == FlyoutViewState.Hidden) ||
            (oldState == FlyoutViewState.Hidden && newState == FlyoutViewState.Opening) ||
            (oldState == FlyoutViewState.Opening && newState == FlyoutViewState.Open) ||
            (oldState == FlyoutViewState.Open && newState == FlyoutViewState.Closing_Stage1) ||
            (oldState == FlyoutViewState.Closing_Stage1 && newState == FlyoutViewState.Closing_Stage2) ||
            (oldState == FlyoutViewState.Closing_Stage1 && newState == FlyoutViewState.Hidden) ||
            (oldState == FlyoutViewState.Closing_Stage2 && newState == FlyoutViewState.Hidden);
        Debug.Assert(isValidStateTransition);
    }

    public void OpenPopup(object vm, FrameworkElement container)
    {
        Dialog.IsVisible = false;
        var parent = IsRecordingItem(vm) ? _recordingViewModel : _mainViewModel;

        // Only the flyout offers "Hide": it hides the app or device from the flyout (the mixer keeps showing it).
        if (vm is IAppItemViewModel app)
        {
            Dialog.Focused = new FocusedAppItemViewModel(parent, app,
                () => _settings.HideInFlyout(HiddenFlyoutItemKind.App, app.AppId, app.DisplayName));
        }
        else if (vm is DeviceViewModel device)
        {
            // The default device is always shown, so it has no Hide button.
            Action hide = device.Id == parent.Default?.Id ? null : () => _settings.HideInFlyout(
                parent.IsRecording ? HiddenFlyoutItemKind.RecordingDevice : HiddenFlyoutItemKind.PlaybackDevice, device.Id, device.DisplayName);
            var deviceViewModel = new FocusedDeviceViewModel(parent, device, hide);
            if (deviceViewModel.IsApplicable)
            {
                Dialog.Focused = deviceViewModel;
            }
        }
        else
        {
            Dialog.Focused = (IFocusedViewModel)vm;
        }

        if (Dialog.Focused != null)
        {
            Dialog.Focused.RequestClose += () => Dialog.IsVisible = false;
            Dialog.Source = container;
            Dialog.IsVisible = true;
        }
    }

    private int OnMouseWheelEvent(object sender, System.Windows.Forms.MouseEventArgs e)
    {
        var existing = _mainViewModel.Default;
        if (existing != null)
        {
            if (!_winRect.Contains(new Point(e.X, e.Y)))
            {
                existing.IncrementVolume(Math.Sign(e.Delta) * 2);
                return -1;
            }
        }
        return 0;
    }

    public void BeginOpen(InputType inputType)
    {
        if (State == FlyoutViewState.Hidden)
        {
            LastInput = inputType;
            ChangeState(FlyoutViewState.Opening);
        }

        if (_settings.UseGlobalMouseWheelHook)
        {
            _mh.SetHook();
        }
    }

    public void BeginClose(InputType inputType)
    {
        if (State == FlyoutViewState.Open)
        {
            LastInput = inputType;
            ChangeState(FlyoutViewState.Closing_Stage1);
        }
        else if (State == FlyoutViewState.Opening)
        {
            _closedDuringOpen = true;
        }

        _mh.UnHook();
    }

    public void OpenFlyout(InputType inputType)
    {
        switch (State)
        {
            case FlyoutViewState.Hidden:
                BeginOpen(inputType);
                break;
            case FlyoutViewState.Open:
                BeginClose(inputType);
                break;
        }
    }

    public void OnDeactivated(object sender, EventArgs e)
    {
        if (State == FlyoutViewState.Opening)
        {
            return;
        }
        BeginClose(InputType.Command);
    }

    public void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            if (Dialog.IsVisible)
            {
                Dialog.IsVisible = false;
            }
            else
            {
                BeginClose(InputType.Keyboard);
            }
        }
        else if (Keyboard.Modifiers == ModifierKeys.Alt && e.SystemKey == Key.Space)
        {
            // Disable the system menu.
            e.Handled = true;
        }
    }

    public void OnClosing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        e.Cancel = true;
        BeginClose(InputType.Keyboard);
    }

    public void OnLightDismissBorderPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        Dialog.IsVisible = false;
        e.Handled = true;
    }
}
