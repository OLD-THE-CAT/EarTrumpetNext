using EarTrumpet.DataModel.Audio;
using EarTrumpet.DataModel.WindowsAudio;
using EarTrumpet.Extensions;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows.Data;
using Windows.Win32.Media.Audio;

namespace EarTrumpet.UI.ViewModels;

public class DeviceViewModel : AudioSessionViewModel, IDeviceViewModel
{
    public class DisplayNameComparer : IComparer<DeviceViewModel>
    {
        public int Compare(DeviceViewModel one, DeviceViewModel two)
        {
            return string.Compare(one.DisplayName, two.DisplayName, StringComparison.CurrentCultureIgnoreCase);
        }
    }

    public static readonly DisplayNameComparer CompareByDisplayName = new();

    public enum DeviceIconKind
    {
        Mute,
        Bar0,
        Bar1,
        Bar2,
        Bar3,
        Microphone,
        MicrophoneMute,
    }

    // The crossed-out microphone that Windows 11 shows for a muted microphone (Segoe MDL2 Assets "MicOff2"). Older
    // Windows 10 builds may not have it in the font, so fall back to the microphone with a "no" sign ("MicOff").
    public static string MutedMicrophoneGlyph { get; } =
        new System.Windows.Media.Typeface("Segoe MDL2 Assets").TryGetGlyphTypeface(out var font) && font.CharacterToGlyphMap.ContainsKey(0xF781)
            ? ""
            : "";

    public string DisplayName => _device.DisplayName;
    public string AccessibleName => FormatAccessibleName(DisplayName);
    public string DeviceDescription => ((IAudioDeviceWindowsAudio)_device).DeviceDescription;
    public string EnumeratorName => ((IAudioDeviceWindowsAudio)_device).EnumeratorName;
    public string InterfaceName => ((IAudioDeviceWindowsAudio)_device).InterfaceName;
    // Speakers, headphones, headset or a display (the tray icon "By device type").
    public AudioDeviceType DeviceType => (_device as IAudioDeviceWindowsAudio)?.DeviceType ?? AudioDeviceType.Speakers;
    public ObservableCollection<IAppItemViewModel> Apps { get; }

    // A microphone (recording device): its apps show the crossed-out microphone when muted, not the speaker.
    public bool IsRecording => _device.Parent?.Kind == AudioDeviceKind.Recording.ToString();

    // The flyout's app list: Apps without the apps hidden from the flyout (the mixer lists Apps itself).
    public ICollectionView FlyoutApps => _flyoutApps ??= new ListCollectionView(Apps)
    {
        Filter = item => !App.Settings.IsHiddenInFlyout(((IAppItemViewModel)item).AppId),
    };

    // Called by the flyout when the hidden list changes.
    public void RefreshFlyoutApps() => _flyoutApps?.Refresh();

    private ListCollectionView _flyoutApps;

    public bool IsDisplayNameVisible
    {
        get => _isDisplayNameVisible;
        set
        {
            if (_isDisplayNameVisible != value)
            {
                _isDisplayNameVisible = value;
                RaisePropertyChanged(nameof(IsDisplayNameVisible));
            }
        }
    }

    public DeviceIconKind IconKind
    {
        get => _iconKind;
        set
        {
            if (_iconKind != value)
            {
                _iconKind = value;
                RaisePropertyChanged(nameof(IconKind));
            }
        }
    }

    protected readonly IAudioDevice _device;
    protected readonly IAudioDeviceManager _deviceManager;
    protected readonly WeakReference<DeviceCollectionViewModel> _parent;
    private bool _isDisplayNameVisible;
    private DeviceIconKind _iconKind;

    public DeviceViewModel(DeviceCollectionViewModel parent, IAudioDeviceManager deviceManager, IAudioDevice device) : base(device)
    {
        _deviceManager = deviceManager;
        _device = device;
        _parent = new WeakReference<DeviceCollectionViewModel>(parent);
        Apps = [];

        _device.PropertyChanged += OnPropertyChanged;
        _device.Groups.CollectionChanged += OnCollectionChanged;

        foreach (var session in _device.Groups)
        {
            Apps.AddSorted(new AppItemViewModel(this, session), AppItemViewModel.CompareByExeName);
        }

        UpdateMasterVolumeIcon();
    }

    ~DeviceViewModel()
    {
        _device.PropertyChanged -= OnPropertyChanged;
        _device.Groups.CollectionChanged -= OnCollectionChanged;
    }

    private void OnPropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(_device.IsMuted) ||
            e.PropertyName == nameof(_device.Volume))
        {
            UpdateMasterVolumeIcon();
            RaisePropertyChanged(nameof(AccessibleName));
        }
        else if (e.PropertyName == nameof(_device.DisplayName))
        {
            RaisePropertyChanged(nameof(DisplayName));
            RaisePropertyChanged(nameof(AccessibleName));
        }
    }

    public override void UpdatePeakValueForeground()
    {
        base.UpdatePeakValueForeground();

        foreach (var app in Apps)
        {
            app.UpdatePeakValueForeground();
        }
    }

    private void UpdateMasterVolumeIcon()
    {
        if (_device.Parent.Kind == AudioDeviceKind.Recording.ToString())
        {
            IconKind = _device.IsMuted ? DeviceIconKind.MicrophoneMute : DeviceIconKind.Microphone;
        }
        else
        {
            var isOnWindows11 = Environment.OSVersion.IsAtLeast(OSVersions.Windows11);
            if (_device.IsMuted)
            {
                IconKind = DeviceIconKind.Mute;
            }
            else if (App.Settings.UseLogarithmicVolume)
            {
                if (isOnWindows11)
                {
                    IconKind = _device.Volume switch
                    {
                        >= - 6.1f => DeviceIconKind.Bar3,
                        >= -16.5f => DeviceIconKind.Bar2,
                        >  -96.0f => DeviceIconKind.Bar1,
                        _         => DeviceIconKind.Bar0,
                    };
                }
                else
                {
                    IconKind = _device.Volume switch
                    {
                        >= - 6.4f => DeviceIconKind.Bar3,
                        >= -17.0f => DeviceIconKind.Bar2,
                        >  -96.0f => DeviceIconKind.Bar1,
                        _         => DeviceIconKind.Bar0,
                    };
                }
            }
            else if (isOnWindows11 && _device.Volume > 0.66f)
            {
                IconKind = DeviceIconKind.Bar3;
            }
            else if (!isOnWindows11 && _device.Volume >= 0.66f)
            {
                IconKind = DeviceIconKind.Bar3;
            }
            else if (isOnWindows11 && _device.Volume > 0.33f)
            {
                IconKind = DeviceIconKind.Bar2;
            }
            else if (!isOnWindows11 && _device.Volume >= 0.33f)
            {
                IconKind = DeviceIconKind.Bar2;
            }
            else if (_device.Volume > 0.00f)
            {
                IconKind = DeviceIconKind.Bar1;
            }
            else
            {
                IconKind = DeviceIconKind.Bar0;
            }
        }
    }

    private void OnCollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        switch (e.Action)
        {
            case System.Collections.Specialized.NotifyCollectionChangedAction.Add:
                Debug.Assert(e.NewItems.Count == 1);
                AddSession((IAudioDeviceSession)e.NewItems[0]);
                break;

            case System.Collections.Specialized.NotifyCollectionChangedAction.Remove:
                Debug.Assert(e.OldItems.Count == 1);
                var existing = Apps.FirstOrDefault(x => x.Id == ((IAudioDeviceSession)e.OldItems[0]).Id);
                if (existing != null)
                {
                    Apps.Remove(existing);
                }
                break;

            default:
                throw new NotImplementedException();
        }
    }

    private void AddSession(IAudioDeviceSession session)
    {
        var newSession = new AppItemViewModel(this, session);

        foreach (var app in Apps)
        {
            if (app.DoesGroupWith(newSession))
            {
                // Remove the fake app entry after copying any changes the user did.
                newSession.Volume = app.Volume;
                newSession.IsMuted = app.IsMuted;
                Apps.Remove(app);
                break;
            }
        }

        Apps.AddSorted(newSession, AppItemViewModel.CompareByExeName);
    }

    public void AppMovingToThisDevice(TemporaryAppItemViewModel app)
    {
        app.Expired += OnAppExpired;

        foreach (var childApp in app.ChildApps)
        {
            ((IAudioDeviceManagerWindowsAudio)_deviceManager).UnhideSessionsForProcessId(_device.Id, childApp.ProcessId);
        }

        var hasExistingAppGroup = false;
        foreach (var a in Apps)
        {
            if (a.DoesGroupWith(app))
            {
                hasExistingAppGroup = true;
                break;
            }
        }

        if (!hasExistingAppGroup)
        {
            Apps.AddSorted(app, AppItemViewModel.CompareByExeName);
        }
    }

    private void OnAppExpired(object sender, EventArgs e)
    {
        var app = (TemporaryAppItemViewModel)sender;
        if (Apps.Contains(app))
        {
            app.Expired -= OnAppExpired;
            Apps.Remove(app);
        }
    }

    internal void AppLeavingFromThisDevice(IAppItemViewModel app)
    {
        if (app is TemporaryAppItemViewModel)
        {
            Apps.Remove(app);
        }
    }

    // A pick in the tray icon's menu: the default device (Windows' multimedia role) and, with Settings > Community
    // settings > "Also change the communications device" on, the default communications device too. The second is set
    // even when the device already is the default one, so picking it again brings calls over to it as well.
    public void MakeDefaultDevice()
    {
        _deviceManager.Default = _device;

        if (App.Settings.ChangeCommunicationsDeviceWithDefault && _deviceManager is IAudioDeviceManagerWindowsAudio manager)
        {
            manager.SetDefaultDevice(_device, ERole.eCommunications);
        }
    }
    public void IncrementVolume(float delta) => Volume += delta;
    public override string ToString() => AccessibleName;
}
