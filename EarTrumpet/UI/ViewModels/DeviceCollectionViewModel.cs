using EarTrumpet.DataModel.Audio;
using EarTrumpet.DataModel.WindowsAudio;
using EarTrumpet.Extensions;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using EarTrumpet.UI.Helpers;

namespace EarTrumpet.UI.ViewModels;

public class DeviceCollectionViewModel : BindableBase, IDisposable, IPeakMeterSource
{
    private static readonly string DefaultDeviceChangedProperty = "DefaultDeviceChangedProperty";

    public event EventHandler<DeviceViewModel> DefaultChanged;
    public event Action TrayPropertyChanged;

    public ObservableCollection<DeviceViewModel> AllDevices { get; private set; } = [];
    public DeviceViewModel Default { get; private set; }

    // Recording devices (microphones) get their own collection, separate from the playback one that drives the
    // tray icon, the volume hotkeys and the mouse wheel.
    public bool IsRecording => _deviceManager.Kind == AudioDeviceKind.Recording.ToString();

    private readonly IAudioDeviceManager _deviceManager;
    private readonly AppSettings _settings;
    private bool _isFlyoutVisible;
    private bool _isFullWindowVisible;
    private bool disposedValue;

    public DeviceCollectionViewModel(IAudioDeviceManager deviceManager, AppSettings settings)
    {
        _settings = settings;
        _deviceManager = deviceManager;
        _deviceManager.DefaultChanged += OnDefaultChanged;
        _deviceManager.Devices.CollectionChanged += OnCollectionChanged;
        OnCollectionChanged(null, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }

    private void OnDefaultChanged(object sender, IAudioDevice newDevice)
    {
        if (newDevice == null)
        {
            SetDefault(null);
        }
        else
        {
            var device = AllDevices.FirstOrDefault(d => d.Id == newDevice.Id);
            if (device == null)
            {
                AddDevice(newDevice);
                device = AllDevices.FirstOrDefault(d => d.Id == newDevice.Id);
            }
            SetDefault(device);
        }
    }

    private void SetDefault(DeviceViewModel device)
    {
        if (Default != null)
        {
            Default.PropertyChanged -= OnDefaultDevicePropertyChanged;
        }

        Default = device;
        DefaultChanged?.Invoke(this, Default);

        if (Default != null)
        {
            Default.PropertyChanged += OnDefaultDevicePropertyChanged;
        }

        // Let clients know that even though no properties changed, the underlying object changed.
        OnDefaultDevicePropertyChanged(this, new PropertyChangedEventArgs(DefaultDeviceChangedProperty));
    }

    private void OnDefaultDevicePropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        // IconKind too: the tray icon is drawn from it, and it changes after IsMuted is reported (the device's own handler
        // runs later), so a mute or unmute alone left the icon one step behind (the next change showed the previous state).
        if (e.PropertyName == DefaultDeviceChangedProperty ||
            e.PropertyName == nameof(Default.Volume) ||
            e.PropertyName == nameof(Default.IsMuted) ||
            e.PropertyName == nameof(Default.IconKind) ||
            e.PropertyName == nameof(Default.DisplayName))
        {
            // Only the playback collection drives the tray icon. The recording one (microphones) has no subscriber:
            // invoking the null event threw here, inside the default microphone's own change notification, and the
            // exception skipped the handlers after it - so its mute icon and volume stopped following changes.
            TrayPropertyChanged?.Invoke();
        }
    }

    protected virtual void AddDevice(IAudioDevice device)
    {
        var newDevice = new DeviceViewModel(this, _deviceManager, device);
        AllDevices.AddSorted(newDevice, DeviceViewModel.CompareByDisplayName);
    }

    private void OnCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                var added = ((IAudioDevice)e.NewItems[0]);
                var allExistingAdded = AllDevices.FirstOrDefault(d => d.Id == added.Id);
                if (allExistingAdded == null)
                {
                    AddDevice(added);
                }
                break;

            case NotifyCollectionChangedAction.Remove:
                var removed = ((IAudioDevice)e.OldItems[0]).Id;
                var allExisting = AllDevices.FirstOrDefault(d => d.Id == removed);
                if (allExisting != null)
                {
                    AllDevices.Remove(allExisting);
                }
                break;

            case NotifyCollectionChangedAction.Reset:
                AllDevices.Clear();
                foreach (var device in _deviceManager.Devices)
                {
                    AddDevice(device);
                }
                break;

            default:
                throw new NotImplementedException();
        }
    }

    // Called by PeakMeterClock (shared by the playback and recording collections): read the levels off the UI thread...
    void IPeakMeterSource.UpdatePeakValuesBackground() => _deviceManager.UpdatePeakValues();

    // ...then show them on it.
    void IPeakMeterSource.UpdatePeakValuesForeground()
    {
        foreach (var device in AllDevices)
        {
            device.UpdatePeakValueForeground();
        }
    }

    // The name of a device of this kind by its id, connected or not (null if Windows doesn't know it).
    public string GetDeviceDisplayName(string id) => (_deviceManager as IAudioDeviceManagerWindowsAudio)?.GetDeviceDisplayName(id);

    public void MoveAppToDevice(IAppItemViewModel app, DeviceViewModel dev)
    {
        // Collect all matching apps on all devices.
        var apps = new List<IAppItemViewModel>
        {
            app
        };

        foreach (var device in AllDevices)
        {
            foreach (var deviceApp in device.Apps)
            {
                if (deviceApp.DoesGroupWith(app))
                {
                    if (!apps.Contains(deviceApp))
                    {
                        apps.Add(deviceApp);
                        break;
                    }
                }
            }
        }

        foreach (var foundApp in apps)
        {
            MoveAppToDeviceInternal(foundApp, dev);
        }

        // Collect and move any hidden/moved sessions.
        ((IAudioDeviceManagerWindowsAudio)_deviceManager).MoveHiddenAppsToDevice(app.AppId, dev?.Id);
    }

    private void MoveAppToDeviceInternal(IAppItemViewModel app, DeviceViewModel device)
    {
        var searchId = device?.Id;
        if (device == null)
        {
            searchId = _deviceManager.Default.Id;
        }

        try
        {
            var oldDevice = AllDevices.First(d => d.Apps.Contains(app));
            var newDevice = AllDevices.First(d => searchId == d.Id);

            var isLogicallyMovingDevices = (oldDevice != newDevice);

            var tempApp = new TemporaryAppItemViewModel(this, _deviceManager, app);

            app.MoveToDevice(device?.Id, hide: isLogicallyMovingDevices);

            // Update the UI if the device logically changed places.
            if (isLogicallyMovingDevices)
            {
                oldDevice.AppLeavingFromThisDevice(app);
                newDevice.AppMovingToThisDevice(tempApp);
            }
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"DeviceCollectionViewModel MoveAppToDeviceInternal Failed: {ex}");
        }
    }

    private void StartOrStopPeakTimer()
    {
        PeakMeterClock.SetActive(this, _isFlyoutVisible || _isFullWindowVisible);
    }

    public void OnTrayFlyoutShown()
    {
        _isFlyoutVisible = true;
        StartOrStopPeakTimer();
    }

    public void OnTrayFlyoutHidden()
    {
        _isFlyoutVisible = false;
        StartOrStopPeakTimer();
    }

    public void OnFullWindowClosed()
    {
        _isFullWindowVisible = false;
        StartOrStopPeakTimer();
    }

    public void OnFullWindowOpened()
    {
        _isFullWindowVisible = true;
        StartOrStopPeakTimer();
    }

    public string GetTrayToolTip()
    {
        if (Default != null)
        {
            var volumeText = App.Settings.UseLogarithmicVolume
                ? $"{Default.Volume:0.0} dB"
                : $"{Default.Volume}%";
            var stateText = Default.IsMuted ? Properties.Resources.MutedText : volumeText;
            var prefixText = $"{App.ProductName}: {stateText} - ";
            var deviceName = $"{Default.DeviceDescription} ({Default.EnumeratorName})";

            // Remote Audio devices may not contain an enumerator name or description.

            if (string.IsNullOrWhiteSpace(Default.EnumeratorName))
            {
                deviceName = Default.DeviceDescription;
            }

            if (string.IsNullOrWhiteSpace(Default.DeviceDescription) && string.IsNullOrWhiteSpace(Default.EnumeratorName))
            {
                deviceName = Default.DisplayName;
            }

            // Device name could be null in transient error cases
            if (deviceName == null)
            {
                deviceName = "";
            }

            // API Limitation: "less than 64 chars" for the tooltip.
            deviceName = deviceName.Substring(0, Math.Min(63 - prefixText.Length, deviceName.Length));
            return prefixText + deviceName;
        }
        else
        {
            return Properties.Resources.NoDeviceTrayText;
        }
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposedValue)
        {
            PeakMeterClock.SetActive(this, false);
            disposedValue = true;
        }
    }

    ~DeviceCollectionViewModel()
    {
        Dispose(disposing: false);
    }

    public void Dispose()
    {
        // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }
}