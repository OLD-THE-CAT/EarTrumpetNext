using EarTrumpet.DataModel.Audio;
using EarTrumpet.Diagnosis;
using EarTrumpet.Extensions;
using EarTrumpet.Interop;
using EarTrumpet.Interop.MMDeviceAPI;
using System;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using Windows.Win32;
using Windows.Win32.Media.Audio;
using Windows.Win32.System.Com;
using Windows.Win32.UI.Shell.PropertiesSystem;

namespace EarTrumpet.DataModel.WindowsAudio.Internal;

internal class AudioDeviceManager : IMMNotificationClient, IAudioDeviceManager, IAudioDeviceManagerWindowsAudio
{
    public event EventHandler<IAudioDevice> DefaultChanged;
    public event EventHandler Loaded;

    public ObservableCollection<IAudioDevice> Devices { get; }
    public string Kind => _kind.ToString();

    public IAudioDevice Default
    {
        get => _default;
        set
        {
            if (value != _default)
            {
                SetDefaultDevice(value, ERole.eMultimedia);
                DefaultChanged?.Invoke(this, Default);
            }
        }
    }


    private EDataFlow Flow => _kind == AudioDeviceKind.Playback ? EDataFlow.eRender : EDataFlow.eCapture;

    private static AutoPolicyConfigClientWin7 s_PolicyConfigClient;

    private IMMDeviceEnumerator _enumerator;
    private IAudioDevice _default;
    private readonly Dispatcher _dispatcher;
    private readonly AudioDeviceKind _kind;
    private readonly AudioPolicyConfig _policyConfigService;
    private readonly ConcurrentDictionary<string, IAudioDevice> _deviceMap = new();
    private readonly FilteredCollectionChain<IAudioDevice> _deviceFilter;
    private readonly ObservableCollection<IAudioDevice> _devices = [];

    public AudioDeviceManager(AudioDeviceKind kind)
    {
        _kind = kind;
        _dispatcher = Dispatcher.CurrentDispatcher;
        _policyConfigService = new AudioPolicyConfig(Flow);
        _deviceFilter = new FilteredCollectionChain<IAudioDevice>(_devices, _dispatcher);
        Devices = _deviceFilter.Items;

        TraceLine($"Create");

        Task.Factory.StartNew(() =>
        {
            try
            {
                _enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
                _enumerator.RegisterEndpointNotificationCallback(this);
                _enumerator.EnumAudioEndpoints(Flow, DEVICE_STATE.DEVICE_STATE_ACTIVE, out var devices);
                devices.GetCount(out var deviceCount);

                for (uint i = 0; i < deviceCount; i++)
                {
                    devices.Item(i, out var device);
                    device.GetId(out var deviceId);
                    AddDeviceById(deviceId);
                }

                _dispatcher.Invoke((Action)(() =>
                {
                    QueryDefaultDevice();
                    Loaded?.Invoke(this, null);
                }));
            }
            catch (Exception ex)
            {
                // Even through we're going to be broken, show the tray icon so the user can collect debug data.
                ErrorReporter.LogWarning(ex);

                _dispatcher.Invoke((Action)(() =>
                {
                    Loaded?.Invoke(this, null);
                }));
            }
        });

        TraceLine($"Create Exit");
    }

    ~AudioDeviceManager()
    {
        try
        {
            _enumerator.UnregisterEndpointNotificationCallback(this);
        }
        catch (Exception ex)
        {
            TraceLine($"{ex}");
        }
    }

    private void QueryDefaultDevice()
    {
        TraceLine("QueryDefaultDevice");
        var currentDeviceId = _default?.Id;
        _default = GetDefaultDevice();
        var newDeviceId = _default?.Id;
        if (currentDeviceId != newDeviceId)
        {
            DefaultChanged?.Invoke(this, _default);
        }
    }

    public void SetDefaultDevice(IAudioDevice device, ERole role = ERole.eMultimedia)
    {
        TraceLine($"SetDefaultDevice {device.Id}");

        s_PolicyConfigClient ??= new AutoPolicyConfigClientWin7();

        // Racing with the system, the device may not be valid anymore.
        try
        {
            s_PolicyConfigClient.SetDefaultEndpoint(device.Id, role);
        }
        catch (Exception ex)
        {
            TraceLine($"{ex}");
        }
    }

    public IAudioDevice GetDefaultDevice(ERole eRole = ERole.eMultimedia)
    {
        try
        {
            _enumerator.GetDefaultAudioEndpoint(Flow, ERole.eMultimedia, out var rawDevice);
            rawDevice.GetId(out var rawDeviceId);
            TryFind(rawDeviceId.ToString(), out var device);
            return device;
        }
        catch (Exception ex) when (ex.Is(HRESULT.ERROR_NOT_FOUND))
        {
            // Expected.
            return null;
        }
    }

    public void MoveHiddenAppsToDevice(string appId, string id)
    {
        foreach (var device in _devices)
        {
            ((IAudioDeviceInternal)device).MoveHiddenAppsToDevice(appId, id);
        }
    }

    public void UnhideSessionsForProcessId(string deviceId, uint processId)
    {
        if (TryFind(deviceId, out var device))
        {
            ((IAudioDeviceInternal)device).UnhideSessionsForProcessId(processId);
        }
    }

    public void UpdatePeakValues()
    {
        foreach (var device in _devices.ToArray())
        {
            ((IAudioDeviceInternal)device).UpdatePeakValue();
        }
    }

    void IMMNotificationClient.OnDeviceAdded(PCWSTR pwstrDeviceId)
    {
        TraceLine($"OnDeviceAdded {pwstrDeviceId}");
        AddDeviceById(pwstrDeviceId);
        ScheduleRefresh("device added");
    }

    private void AddDeviceById(PCWSTR pwstrDeviceId)
    {
        if (!TryFind(pwstrDeviceId.ToString(), out var unused))
        {
            try
            {
                _enumerator.GetDevice(pwstrDeviceId, out var device);
                device.GetState(out var deviceState);
                ((IMMEndpoint)device).GetDataFlow(out var deviceDataFlow);
                if (deviceDataFlow == Flow &&
                    deviceState == DEVICE_STATE.DEVICE_STATE_ACTIVE)
                {
                    var newDevice = new AudioDevice(this, device, _dispatcher);

                    _dispatcher.Invoke((Action)(() =>
                    {
                        // We must check again on the UI thread to avoid adding a duplicate device.
                        if (!TryFind(pwstrDeviceId.ToString(), out var unused1))
                        {
                            Add(newDevice);
                        }
                    }));
                }
            }
            catch (Exception ex)
            {
                // We catch Exception here because IMMDevice::Activate can return E_POINTER/NullReferenceException, as well as other expcetions listed here:
                // https://docs.microsoft.com/en-us/dotnet/framework/interop/how-to-map-hresults-and-exceptions
                TraceLine($"{ex}");
            }
        }
    }

    void IMMNotificationClient.OnDeviceRemoved(PCWSTR pwstrDeviceId)
    {
        TraceLine($"OnDeviceRemoved {pwstrDeviceId}");
        RemoveDeviceById(pwstrDeviceId.ToString());
        ScheduleRefresh("device removed");
    }

    private void RemoveDeviceById(string deviceId)
    {
        _dispatcher.Invoke((Action)(() =>
        {
            if (TryFind(deviceId, out var dev))
            {
                Remove(dev);
            }
        }));
    }

    void IMMNotificationClient.OnDefaultDeviceChanged(EDataFlow flow, ERole role, PCWSTR pwstrDefaultDeviceId)
    {
        if (flow == Flow)
        {
            TraceLine($"OnDefaultDeviceChanged {pwstrDefaultDeviceId}");

            _dispatcher.Invoke((Action)(() =>
            {
                QueryDefaultDevice();
            }));
        }
    }

    void IMMNotificationClient.OnDeviceStateChanged(PCWSTR pwstrDeviceId, DEVICE_STATE dwNewState)
    {
        TraceLine($"OnDeviceStateChanged {pwstrDeviceId} {dwNewState}");
        switch (dwNewState)
        {
            case DEVICE_STATE.DEVICE_STATE_ACTIVE:
                AddDeviceById(pwstrDeviceId);
                break;
            case DEVICE_STATE.DEVICE_STATE_DISABLED:
            case DEVICE_STATE.DEVICE_STATE_NOTPRESENT:
            case DEVICE_STATE.DEVICE_STATE_UNPLUGGED:
                RemoveDeviceById(pwstrDeviceId.ToString());
                break;
            default:
                TraceLine($"Unknown DEVICE_STATE: {dwNewState}");
                break;
        }
        ScheduleRefresh("device state changed");
    }

    void IMMNotificationClient.OnPropertyValueChanged(PCWSTR pwstrDeviceId, PROPERTYKEY key)
    {
        TraceLine($"OnPropertyValueChanged {pwstrDeviceId} {key.fmtid},{key.pid}");
        if (TryFind(pwstrDeviceId.ToString(), out var dev))
        {
            if (PInvoke.PKEY_AudioEndPoint_Interface.Equals(key))
            {
                // We're racing with the system, the device may not be resolvable anymore.
                try
                {
                    _enumerator.GetDevice(dev.Id, out var device);
                    ((AudioDevice)dev).DevicePropertiesChanged(device);
                }
                catch (Exception ex)
                {
                    TraceLine($"{ex}");
                }
            }
        }
    }

    public void SetDefaultEndPoint(string id, uint processId)
    {
        // Note: We found it unexpected that SetDefaultEndPoint
        // would accept an id for an 'invalid' device and then 
        // no audio will be heard from any device for the given pid.
        if (id == null || TryFind(id, out _))
        {
            _policyConfigService.SetDefaultEndPoint(id, processId);
        }
    }

    public string GetDefaultEndPoint(uint processId)
    {
        if (Environment.OSVersion.IsAtLeast(OSVersions.RS4))
        {
            return _policyConfigService.GetDefaultEndPoint(processId);
        }
        return null;
    }

    // GetDevice also finds endpoints that are unplugged, not present or disabled, not only the active ones in the list.
    public string GetDeviceDisplayName(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        if (TryFind(id, out var known))
        {
            return known.DisplayName;
        }

        try
        {
            _enumerator.GetDevice(id, out var device);
            device.OpenPropertyStore(STGM.STGM_READ, out var propStore);
            var name = propStore.GetValue<string>(PInvoke.PKEY_Device_FriendlyName);
            return string.IsNullOrWhiteSpace(name) ? null : name;
        }
        catch (Exception ex)
        {
            TraceLine($"GetDeviceDisplayName {id}: {ex.Message}");
            return null;
        }
    }

    public void AddFilter(Func<ObservableCollection<IAudioDevice>, ObservableCollection<IAudioDevice>> filter)
    {
        _deviceFilter.AddFilter(filter);
    }

    private void Add(IAudioDevice device)
    {
        if (_deviceMap.TryAdd(device.Id, device))
        {
            _devices.Add(device);
        }
    }

    private void Remove(IAudioDevice device)
    {
        if (_deviceMap.TryRemove(device.Id, out _))
        {
            _devices.Remove(device);

            // Stop the removed device (and its sessions) from receiving system callbacks. Without this the
            // registrations keep the stale objects alive forever, and they keep reacting to audio events.
            if (device is AudioDevice audioDevice)
            {
                Task.Run(audioDevice.Release);
            }
        }
    }

    private bool TryFind(string deviceId, out IAudioDevice found)
    {
        if (deviceId == null)
        {
            found = null;
            return false;
        }

        return _deviceMap.TryGetValue(deviceId, out found);
    }

    private void TraceLine(string message)
    {
        System.Diagnostics.Trace.WriteLine($"AudioDeviceManager-({_kind}) {message}");
    }

    public void RefreshAllDevices()
    {
        ScheduleRefresh("refresh requested");
    }

    private const int MaxConsecutiveRetries = 5;
    private int _consecutiveRetries;

    internal void RequestRefresh(string reason, bool isRetry = false)
    {
        if (isRetry)
        {
            // Retries come from a refresh that itself hit an invalid device. Bound them so a permanently broken
            // device can't keep us rebuilding every few seconds.
            if (Interlocked.Increment(ref _consecutiveRetries) > MaxConsecutiveRetries)
            {
                TraceLine($"RequestRefresh ignored, too many retries ({reason})");
                return;
            }
        }
        else
        {
            Interlocked.Exchange(ref _consecutiveRetries, 0);
        }

        ScheduleRefresh(reason);
    }

    // When endpoints come and go (USB/Bluetooth headsets, sleep/resume, driver mode switches) Windows can
    // invalidate the session managers and session controls we hold. We then stop receiving OnSessionCreated
    // for those devices and applications silently disappear until EarTrumpet is restarted.
    // See https://github.com/File-New-Project/EarTrumpet/issues/1305 and
    // https://learn.microsoft.com/windows/win32/coreaudio/recovering-from-an-invalid-device-error
    //
    // To recover we do the in-process equivalent of a restart: once the device topology has settled, we
    // rebuild every device (and with it the session manager, its notification registration and the session list).
    private static readonly TimeSpan s_refreshDelay = TimeSpan.FromSeconds(2);
    private readonly object _refreshTimerLock = new();
    private readonly object _refreshLock = new();
    private System.Threading.Timer _refreshTimer;

    private void ScheduleRefresh(string reason)
    {
        TraceLine($"ScheduleRefresh ({reason})");

        lock (_refreshTimerLock)
        {
            // Timer callbacks run on the thread pool (MTA). This matters: session notifications are only
            // delivered to session managers that were registered from an MTA thread, never from the UI thread.
            _refreshTimer ??= new System.Threading.Timer(_ => RefreshAllDevicesNow(), null, System.Threading.Timeout.InfiniteTimeSpan, System.Threading.Timeout.InfiniteTimeSpan);

            // Restart the countdown on every event so a burst of notifications results in a single refresh.
            _refreshTimer.Change(s_refreshDelay, System.Threading.Timeout.InfiniteTimeSpan);
        }
    }

    private void RefreshAllDevicesNow()
    {
        lock (_refreshLock)
        {
            TraceLine("RefreshAllDevices Start");

            try
            {
                try
                {
                    _enumerator?.UnregisterEndpointNotificationCallback(this);
                }
                catch (Exception ex)
                {
                    TraceLine($"{ex}");
                }

                var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
                enumerator.RegisterEndpointNotificationCallback(this);
                _enumerator = enumerator;

                // Build the replacement devices off the UI thread, then swap them in all at once.
                var freshDevices = new System.Collections.Generic.List<IAudioDevice>();
                enumerator.EnumAudioEndpoints(Flow, DEVICE_STATE.DEVICE_STATE_ACTIVE, out var devices);
                devices.GetCount(out var deviceCount);
                for (uint i = 0; i < deviceCount; i++)
                {
                    try
                    {
                        devices.Item(i, out var device);
                        freshDevices.Add(new AudioDevice(this, device, _dispatcher));
                    }
                    catch (Exception ex)
                    {
                        // The device may have gone away while we were enumerating.
                        TraceLine($"{ex}");
                    }
                }

                _dispatcher.Invoke((Action)(() =>
                {
                    foreach (var device in _devices.ToArray())
                    {
                        Remove(device);
                    }

                    foreach (var device in freshDevices)
                    {
                        Add(device);
                    }

                    // Forget the old default so QueryDefaultDevice raises DefaultChanged with the new object.
                    _default = null;
                    QueryDefaultDevice();
                }));

                TraceLine($"RefreshAllDevices Done ({freshDevices.Count} devices)");
            }
            catch (Exception ex)
            {
                ErrorReporter.LogWarning(ex);
            }
        }
    }
}
