using EarTrumpet.DataModel.AppInformation;
using EarTrumpet.DataModel.WindowsAudio;
using EarTrumpet.DataModel.WindowsAudio.Internal;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Threading;
using Windows.Win32.Media.Audio;

namespace EarTrumpet.DataModel.Audio.Demo;

/// <summary>
///     Made-up devices and apps instead of the real ones, for screenshots (the welcome window gallery, the README):
///     set EARTRUMPET_DEMO=1 before starting EarTrumpet. Nothing here talks to Windows audio: changing a volume or the
///     default device only changes these objects. App icons come from apps installed in their usual folders (a missing
///     one just shows no icon).
/// </summary>
internal static class DemoAudio
{
    public static bool IsEnabled { get; } = Environment.GetEnvironmentVariable("EARTRUMPET_DEMO") == "1";

    internal static bool IsRussian => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru";

    internal static string Text(string english, string russian) => IsRussian ? russian : english;

    internal static string ProgramFiles(string path) => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), path);
    internal static string ProgramFilesX86(string path) => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), path);

    // Discord keeps its executable in a versioned folder (%LocalAppData%\Discord\app-1.0.9xxx).
    internal static string Discord()
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Discord");
        return Directory.Exists(root)
            ? Directory.GetDirectories(root, "app-*").OrderBy(d => d, StringComparer.OrdinalIgnoreCase).Select(d => Path.Combine(d, "Discord.exe")).LastOrDefault(File.Exists)
            : null;
    }
}

internal class DemoAudioDeviceManager : IAudioDeviceManager, IAudioDeviceManagerWindowsAudio
{
    public event EventHandler<IAudioDevice> DefaultChanged;
    public event EventHandler Loaded;

    private IAudioDevice _default;

    // Apps assigned to a device (Move), by process id, as Windows keeps them. A made-up device that isn't connected:
    // it has a name but isn't in Devices.
    private readonly Dictionary<uint, string> _persistedEndPoints = [];
    private static readonly string DisconnectedHeadphonesId = $"demo-{AudioDeviceKind.Playback}-bluetooth";

    public DemoAudioDeviceManager(AudioDeviceKind kind)
    {
        Kind = kind.ToString();
        if (kind == AudioDeviceKind.Playback)
        {
            var speakers = AddDevice("speakers", DemoAudio.Text("Speakers (Realtek Audio)", "Динамики (Realtek Audio)"), 0.72f, 0.55f);
            speakers.AddApp(DemoAudio.Text("System sounds", "Системные звуки"), "*SystemSounds", AppInformationFactory.CreateForProcess(0).SmallLogoPath, 0.5f, 0f, isSystemSounds: true);
            speakers.AddApp("Microsoft Edge", "msedge", DemoAudio.ProgramFilesX86(@"Microsoft\Edge\Application\msedge.exe"), 0.8f, 0.45f);
            var mediaPlayer = speakers.AddApp("Windows Media Player", "wmplayer", DemoAudio.ProgramFiles(@"Windows Media Player\wmplayer.exe"), 1f, 0.6f);
            // Assigned (Move) to Bluetooth headphones that aren't connected, so Windows plays it on the default device for now:
            // its Move menu shows them "not connected".
            _persistedEndPoints[mediaPlayer.ProcessId] = DisconnectedHeadphonesId;

            var headphones = AddDevice("headphones", DemoAudio.Text("Headphones (USB Audio)", "Наушники (USB Audio)"), 0.5f, 0.35f, AudioDeviceType.Headphones);
            headphones.AddApp("Google Chrome", "chrome", DemoAudio.ProgramFiles(@"Google\Chrome\Application\chrome.exe"), 0.65f, 0.4f);
            headphones.AddApp("Discord", "Discord", DemoAudio.Discord(), 0.9f, 0.25f);

            AddDevice("monitor", DemoAudio.Text("Monitor speakers (HDMI)", "Динамики монитора (HDMI)"), 0.4f, 0f, AudioDeviceType.Display);

            // EARTRUMPET_DEMO_NEW_APP=<seconds>: an app EarTrumpet hasn't seen ("Notepad") starts playing on the speakers
            // that long after the start, at 100% as Windows starts such an app: to check Settings > Community settings >
            // Volume of new apps (NewAppVolume).
            if (int.TryParse(Environment.GetEnvironmentVariable("EARTRUMPET_DEMO_NEW_APP"), out var seconds) && seconds > 0)
            {
                var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(seconds) };
                timer.Tick += (_, __) =>
                {
                    timer.Stop();
                    speakers.AddApp(DemoAudio.Text("Notepad", "Блокнот"), "notepad", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "notepad.exe"), 1f, 0.5f);
                };
                timer.Start();
            }
        }
        else
        {
            var microphone = AddDevice("microphone", DemoAudio.Text("Microphone (USB Audio)", "Микрофон (USB Audio)"), 0.85f, 0.4f);
            microphone.AddApp("Discord", "Discord", DemoAudio.Discord(), 1f, 0.4f);
            microphone.AddApp("Google Chrome", "chrome", DemoAudio.ProgramFiles(@"Google\Chrome\Application\chrome.exe"), 1f, 0.3f);

            AddDevice("array", DemoAudio.Text("Microphone Array (Realtek Audio)", "Микрофонный массив (Realtek Audio)"), 0.7f, 0f);
        }
        _default = Devices[0];

        // The app subscribes right after creating the manager. Like the real one, report the default device first: the
        // flyout puts it on top.
        Dispatcher.CurrentDispatcher.BeginInvoke(() =>
        {
            DefaultChanged?.Invoke(this, _default);
            Loaded?.Invoke(this, EventArgs.Empty);
        });
    }

    // The type tells the tray icon "By device type" which icon to show (speakers, headphones, a display).
    private DemoAudioDevice AddDevice(string id, string name, float volume, float peak, AudioDeviceType type = AudioDeviceType.Speakers)
    {
        var device = new DemoAudioDevice($"demo-{Kind}-{id}", name, this, volume, peak) { DeviceType = type };
        Devices.Add(device);
        return device;
    }

    public IAudioDevice Default
    {
        get => _default;
        set
        {
            _default = value;
            DefaultChanged?.Invoke(this, value);
        }
    }

    public ObservableCollection<IAudioDevice> Devices { get; } = [];
    public string Kind { get; }

    public void UpdatePeakValues() { }
    public void AddFilter(Func<ObservableCollection<IAudioDevice>, ObservableCollection<IAudioDevice>> filter) { }
    public void RefreshAllDevices() { }

    // The default communications device is kept apart from the default one, as Windows does; it shows nowhere, so in
    // the demo it is only remembered (and traced, to check Settings > Community settings > "Also change the
    // communications device").
    private IAudioDevice _communications;

    public void SetDefaultDevice(IAudioDevice device, ERole role)
    {
        if (role == ERole.eCommunications)
        {
            _communications = device;
            System.Diagnostics.Trace.WriteLine($"DemoAudioDeviceManager {Kind} communications device: {device?.DisplayName}");
        }
        else
        {
            Default = device;
        }
    }

    public IAudioDevice GetDefaultDevice(ERole role) => role == ERole.eCommunications ? _communications ?? Default : Default;
    public void SetDefaultEndPoint(string id, uint processId)
    {
        if (string.IsNullOrEmpty(id))
        {
            _persistedEndPoints.Remove(processId);
        }
        else
        {
            _persistedEndPoints[processId] = id;
        }

        // Windows then plays the app on that device (on the default one for "Default"): show it there, as the real
        // device list does once the app plays (Move menu, drag and drop in the mixer).
        var target = (string.IsNullOrEmpty(id) ? _default : Devices.FirstOrDefault(d => d.Id == id)) as DemoAudioDevice;
        var from = Devices.OfType<DemoAudioDevice>().FirstOrDefault(d => d.Groups.Any(g => g.ProcessId == processId));
        if (target != null && from != null && from != target)
        {
            from.MoveAppTo(processId, target);
            System.Diagnostics.Trace.WriteLine($"DemoAudioDeviceManager {Kind} app {processId:x} now on: {target.DisplayName}");
        }
    }

    public string GetDefaultEndPoint(uint processId) => _persistedEndPoints.TryGetValue(processId, out var id) ? id : "";

    public string GetDeviceDisplayName(string id) =>
        Devices.FirstOrDefault(d => d.Id == id)?.DisplayName ??
        (id == DisconnectedHeadphonesId ? DemoAudio.Text("Headphones (Bluetooth)", "Наушники (Bluetooth)") : null);
    public void MoveHiddenAppsToDevice(string appId, string deviceId) { }
    public void UnhideSessionsForProcessId(string deviceId, uint processId) { }
}

// Volume as a 0..1 scalar; the logarithmic view is derived from it (EarTrumpet shows either, per its settings).
internal abstract class DemoStream : BindableBase, IStreamWithVolumeControl
{
    private const float MinDb = -65.25f;
    private float _volume;
    private bool _isMuted;

    protected DemoStream(string id, float volume, float peak)
    {
        Id = id;
        _volume = volume;
        PeakValue1 = peak;
        PeakValue2 = peak * 0.9f;
    }

    public string Id { get; }

    public bool IsMuted
    {
        get => _isMuted;
        set
        {
            if (_isMuted != value)
            {
                _isMuted = value;
                RaisePropertyChanged(nameof(IsMuted));
            }
        }
    }

    public float Volume
    {
        get => App.Settings.UseLogarithmicVolume ? GetVolumeLogarithmic() : _volume;
        set
        {
            if (App.Settings.UseLogarithmicVolume)
            {
                SetVolumeLogarithmic(value);
            }
            else
            {
                SetVolumeScalar(value);
            }
        }
    }

    public float PeakValue1 { get; }
    public float PeakValue2 { get; }

    public float GetVolumeScalar() => _volume;
    public float GetVolumeLogarithmic() => _volume <= 0 ? MinDb : Math.Max(MinDb, 20 * MathF.Log10(_volume));

    public void SetVolumeScalar(float value)
    {
        _volume = Math.Clamp(value, 0, 1);
        RaisePropertyChanged(nameof(Volume));
    }

    public void SetVolumeLogarithmic(float value) => SetVolumeScalar(value <= MinDb ? 0 : MathF.Pow(10, value / 20));
}

internal class DemoAudioDevice : DemoStream, IAudioDeviceWindowsAudio, IAudioDeviceInternal
{
    public DemoAudioDevice(string id, string displayName, IAudioDeviceManager parent, float volume, float peak) : base(id, volume, peak)
    {
        DisplayName = displayName;
        Parent = parent;
    }

    public DemoAudioDeviceSession AddApp(string displayName, string appId, string iconPath, float volume, float peak, bool isSystemSounds = false)
    {
        var session = new DemoAudioDeviceSession(this, $"{Id}-{appId}", displayName, appId, iconPath, volume, peak, isSystemSounds);
        Groups.Add(new AudioDeviceSessionGroup(this, session));
        return session;
    }

    internal void MoveAppTo(uint processId, DemoAudioDevice target)
    {
        var group = Groups.First(g => g.ProcessId == processId);
        Groups.Remove(group);
        foreach (var session in ((AudioDeviceSessionGroup)group).Sessions.OfType<DemoAudioDeviceSession>().ToArray())
        {
            session.Parent = target;
            target.Groups.Add(new AudioDeviceSessionGroup(target, session));
        }
    }

    public string DisplayName { get; }
    public string IconPath => null;
    public IAudioDeviceManager Parent { get; }
    public ObservableCollection<IAudioDeviceSession> Groups { get; } = [];
    public IEnumerable<IAudioDeviceChannel> Channels { get; } = [];
    public string EnumeratorName => "Demo";
    public string InterfaceName => DisplayName;
    public string DeviceDescription => DisplayName;
    public AudioDeviceType DeviceType { get; init; }

    public void AddFilter(Func<ObservableCollection<IAudioDeviceSession>, ObservableCollection<IAudioDeviceSession>> filter) { }
    public void UpdatePeakValue() { }
    public void MoveHiddenAppsToDevice(string appId, string id) { }
    public void UnhideSessionsForProcessId(uint processId) { }
}

internal class DemoAudioDeviceSession : DemoStream, IAudioDeviceSessionInternal
{
    public DemoAudioDeviceSession(IAudioDevice parent, string id, string displayName, string appId, string iconPath, float volume, float peak, bool isSystemSounds)
        : base(id, volume, peak)
    {
        Parent = parent;
        DisplayName = displayName;
        AppId = appId;
        IconPath = iconPath;
        IsSystemSoundsSession = isSystemSounds;
    }

    public IEnumerable<IAudioDeviceSessionChannel> Channels { get; } = [];
    // Changes when the app is moved to another device (DemoAudioDevice.MoveAppTo).
    public IAudioDevice Parent { get; set; }
    public string DisplayName { get; }
    public string ExeName => AppId;
    public string IconPath { get; }
    public bool IsDesktopApp => true;
    public bool IsSystemSoundsSession { get; }
    // Made up, one per app: odd, so never a real process (Windows process ids are multiples of 4). Only the demo device
    // manager uses it, to keep which device each app is assigned to.
    public uint ProcessId { get; } = (uint)System.Threading.Interlocked.Add(ref s_nextProcessId, 2);
    private static int s_nextProcessId = 0x7FFF0001;
    public string AppId { get; }
    public string PackageInstallPath => null;
    public SessionState State => SessionState.Active;
    public ObservableCollection<IAudioDeviceSession> Children { get; } = [];
    public Guid GroupingParam { get; } = Guid.NewGuid();

    public void Hide() { }
    public void UnHide() { }
    public void MoveToDevice(string id, bool hide) { }
    public void UpdatePeakValueBackground() { }
}
