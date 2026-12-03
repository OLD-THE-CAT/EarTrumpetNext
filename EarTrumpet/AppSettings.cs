using EarTrumpet.DataModel.Storage;
using EarTrumpet.Extensions;
using EarTrumpet.Interop.Helpers;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using static EarTrumpet.Interop.User32;

namespace EarTrumpet;

/// <summary>
///     How tightly the flyout and mixer rows are packed.
/// </summary>
public enum LayoutDensity
{
    Standard,
    Compact,
    VeryCompact,
}

/// <summary>
///     The notification area (tray) icon. The order is the order of the choices in Settings > Appearance.
/// </summary>
public enum TrayIconStyle
{
    // Stored by name, so the order (the order of the list in Settings) can change. A name no longer here (Horn, a
    // colored horn until 3.0.0) reads as the default.
    System,         // the Windows 11 speaker (Fluent regular), follows the volume and mute (the default)
    FilledSpeaker,  // Fluent filled speaker, follows the volume and mute
    ByDeviceType,   // the default device's kind (Fluent regular): speakers (follow the volume), headphones, headset, a display
    HeadphonesWave, // headphones with sound (Fluent regular)
    SoundWave,      // sound wave in a circle (Fluent regular)
    Headphones,     // colored headphones (Fluent)
    Megaphone,      // colored megaphone (Fluent)
    Sliders,        // colored sliders (Fluent)
    Legacy,         // the icon of older EarTrumpet versions
}

/// <summary>
///     Windows 11 style: how a volume slider shows that the cursor is over it (the mouse wheel then changes its volume).
///     Every option also grows the knob's dot a little.
/// </summary>
public enum SliderHoverStyle
{
    ThickRail,  // the rail gets thicker
    Highlight,  // a soft rounded highlight fades in behind the slider
    AccentRail, // the empty part of the rail takes a pale accent color
    Dot,        // only the dot
}

/// <summary>
///     Look of the controls: Windows 10 style (the original EarTrumpet look) or Windows 11 style (round slider thumbs, cards).
///     The names are what the settings store, so they stay as they were.
/// </summary>
public enum VisualStyle
{
    Classic, // Windows 10
    Modern,  // Windows 11
}

/// <summary>
///     Light/dark look of EarTrumpet's windows, flyout and menus. System follows Windows.
/// </summary>
public enum AppTheme
{
    System,
    Light,
    Dark,
}

/// <summary>
///     System material drawn behind the settings and mixer windows (Windows 11 22H2+). None means a solid background.
/// </summary>
public enum WindowBackdrop
{
    None,
    Mica,
    MicaAlt,
    Acrylic,
}

public class AppSettings
{
    public event EventHandler<TrayIconStyle> TrayIconStyleChanged;
    public event EventHandler<EventArgs> UseLogarithmicVolumeChanged;
    public event EventHandler<LayoutDensity> LayoutDensityChanged;
    public event EventHandler<VisualStyle> VisualStyleChanged;
    public event EventHandler<bool> ShowSliderThumbRingChanged;
    public event EventHandler<bool> ColorMutedSlidersChanged;
    public event EventHandler<SliderHoverStyle> SliderHoverStyleChanged;
    public event EventHandler<WindowBackdrop> WindowBackdropChanged;
    public event EventHandler<bool> ShowRecordingDevicesChanged;
    public event EventHandler<bool> ShowRecordingDevicesInSeparateColumnChanged;
    public event EventHandler<AppTheme> AppThemeChanged;
    public event EventHandler<EventArgs> HiddenFlyoutItemsChanged;
    public event Action FlyoutHotkeyTyped;
    public event Action MixerHotkeyTyped;
    public event Action SettingsHotkeyTyped;
    public event Action AbsoluteVolumeUpHotkeyTyped;
    public event Action AbsoluteVolumeDownHotkeyTyped;

    private readonly ISettingsBag _settings = StorageFactory.GetSettings();

    public void RegisterHotkeys()
    {
        HotkeyManager.Current.Register(FlyoutHotkey);
        HotkeyManager.Current.Register(MixerHotkey);
        HotkeyManager.Current.Register(SettingsHotkey);
        HotkeyManager.Current.Register(AbsoluteVolumeUpHotkey);
        HotkeyManager.Current.Register(AbsoluteVolumeDownHotkey);

        HotkeyManager.Current.KeyPressed += (hotkey) =>
        {
            if (hotkey.Equals(FlyoutHotkey))
            {
                Trace.WriteLine("AppSettings FlyoutHotkeyTyped");
                FlyoutHotkeyTyped?.Invoke();
            }
            else if (hotkey.Equals(SettingsHotkey))
            {
                Trace.WriteLine("AppSettings SettingsHotkeyTyped");
                SettingsHotkeyTyped?.Invoke();
            }
            else if (hotkey.Equals(MixerHotkey))
            {
                Trace.WriteLine("AppSettings MixerHotkeyTyped");
                MixerHotkeyTyped?.Invoke();
            }
            else if (hotkey.Equals(AbsoluteVolumeUpHotkey))
            {
                Trace.WriteLine("AppSettings AbsoluteVolumeUpHotkeyTyped");
                AbsoluteVolumeUpHotkeyTyped?.Invoke();
            }
            else if (hotkey.Equals(AbsoluteVolumeDownHotkey))
            {
                Trace.WriteLine("AppSettings AbsoluteVolumeDownHotkeyTyped");
                AbsoluteVolumeDownHotkeyTyped?.Invoke();
            }
        };
    }

    public HotkeyData FlyoutHotkey
    {
        get => _settings.Get("Hotkey", new HotkeyData { });
        set
        {
            HotkeyManager.Current.Unregister(FlyoutHotkey);
            _settings.Set("Hotkey", value);
            HotkeyManager.Current.Register(FlyoutHotkey);
        }
    }

    public HotkeyData MixerHotkey
    {
        get => _settings.Get("MixerHotkey", new HotkeyData { });
        set
        {
            HotkeyManager.Current.Unregister(MixerHotkey);
            _settings.Set("MixerHotkey", value);
            HotkeyManager.Current.Register(MixerHotkey);
        }
    }

    public HotkeyData SettingsHotkey
    {
        get => _settings.Get("SettingsHotkey", new HotkeyData { });
        set
        {
            HotkeyManager.Current.Unregister(SettingsHotkey);
            _settings.Set("SettingsHotkey", value);
            HotkeyManager.Current.Register(SettingsHotkey);
        }
    }

    public HotkeyData AbsoluteVolumeUpHotkey
    {
        get => _settings.Get("AbsoluteVolumeUpHotkey", new HotkeyData { });
        set
        {
            HotkeyManager.Current.Unregister(AbsoluteVolumeUpHotkey);
            _settings.Set("AbsoluteVolumeUpHotkey", value);
            HotkeyManager.Current.Register(AbsoluteVolumeUpHotkey);
        }
    }

    public HotkeyData AbsoluteVolumeDownHotkey
    {
        get => _settings.Get("AbsoluteVolumeDownHotkey", new HotkeyData { });
        set
        {
            HotkeyManager.Current.Unregister(AbsoluteVolumeDownHotkey);
            _settings.Set("AbsoluteVolumeDownHotkey", value);
            HotkeyManager.Current.Register(AbsoluteVolumeDownHotkey);
        }
    }

    // The former on/off "legacy tray icon" setting; only read to pick the first TrayIconStyle (see below).
    private bool UseLegacyIcon
    {
        get
        {
            // Note: Legacy compat, we used to write string bools.
            var ret = _settings.Get("UseLegacyIcon", "False");
            _ = bool.TryParse(ret, out var isUseLegacyIcon);
            return isUseLegacyIcon;
        }
    }

    // The notification area (tray) icon (Settings > Appearance). Until it is picked, it follows the former "Use the
    // legacy EarTrumpet icon" switch: the old EarTrumpet icon if that was on, the Windows speaker otherwise.
    public TrayIconStyle TrayIconStyle
    {
        get
        {
            var fallback = UseLegacyIcon ? TrayIconStyle.Legacy : TrayIconStyle.System;
            var stored = _settings.Get("TrayIconStyle", fallback.ToString());
            return Enum.TryParse(stored, out TrayIconStyle style) && Enum.IsDefined(style) ? style : fallback;
        }
        set
        {
            if (TrayIconStyle != value)
            {
                _settings.Set("TrayIconStyle", value.ToString());
                TrayIconStyleChanged?.Invoke(this, value);
            }
        }
    }

    public bool IsExpanded
    {
        get => _settings.Get("IsExpanded", false);
        set => _settings.Set("IsExpanded", value);
    }

    public bool UseScrollWheelInTray
    {
        get => _settings.Get("UseScrollWheelInTray", true);
        set => _settings.Set("UseScrollWheelInTray", value);
    }

    // On by default in EarTrumpet Next (off in the original): the mouse wheel changes the volume of the slider under the
    // cursor while the flyout is open.
    public bool UseGlobalMouseWheelHook
    {
        get => _settings.Get("UseGlobalMouseWheelHook", true);
        set => _settings.Set("UseGlobalMouseWheelHook", value);
    }

    // Settings > Mouse: how much one mouse wheel notch (and one press of the volume hotkeys) changes the volume, in percent
    // of the slider (see UI.Helpers.VolumeStep), typed in by the user: 1 to 100. One for playback devices and their apps,
    // one for microphones and theirs. Kept in memory: read on every wheel notch.
    public const int DefaultVolumeStep = 2;
    public const int MinVolumeStep = 1;
    public const int MaxVolumeStep = 100;
    private int _playbackVolumeStepCache; // 0: not read yet
    private int _recordingVolumeStepCache;

    public int PlaybackVolumeStep
    {
        get => GetVolumeStep(ref _playbackVolumeStepCache, "PlaybackVolumeStep");
        set => SetVolumeStep(ref _playbackVolumeStepCache, "PlaybackVolumeStep", value);
    }

    public int RecordingVolumeStep
    {
        get => GetVolumeStep(ref _recordingVolumeStepCache, "RecordingVolumeStep");
        set => SetVolumeStep(ref _recordingVolumeStepCache, "RecordingVolumeStep", value);
    }

    private int GetVolumeStep(ref int cache, string key)
    {
        var cached = Volatile.Read(ref cache);
        if (cached <= 0)
        {
            cached = Math.Clamp(_settings.Get(key, DefaultVolumeStep), MinVolumeStep, MaxVolumeStep);
            Volatile.Write(ref cache, cached);
        }
        return cached;
    }

    private void SetVolumeStep(ref int cache, string key, int value)
    {
        value = Math.Clamp(value, MinVolumeStep, MaxVolumeStep);
        _settings.Set(key, value);
        Volatile.Write(ref cache, value);
    }

    public bool HasShownFirstRun
    {
        get => _settings.HasKey("hasShownFirstRun");
        set => _settings.Set("hasShownFirstRun", value);
    }

    // These two are read for every peak meter update of every app and device (many times a second, also off the UI
    // thread), so they are kept in memory: each settings read is a registry read plus XML parsing.
    private int _useLogarithmicVolumeCache = -1; // -1: not read yet, 0: false, 1: true
    private float _logarithmicVolumeMinDbCache = float.NaN;

    public bool UseLogarithmicVolume
    {
        get
        {
            var cached = Volatile.Read(ref _useLogarithmicVolumeCache);
            if (cached < 0)
            {
                cached = _settings.Get("UseLogarithmicVolume", false) ? 1 : 0;
                Volatile.Write(ref _useLogarithmicVolumeCache, cached);
            }
            return cached == 1;
        }
        set
        {
            _settings.Set("UseLogarithmicVolume", value);
            Volatile.Write(ref _useLogarithmicVolumeCache, value ? 1 : 0);
            UseLogarithmicVolumeChanged?.Invoke(this, new EventArgs());
        }
    }

    public float LogarithmicVolumeMinDb
    {
        get
        {
            var cached = Volatile.Read(ref _logarithmicVolumeMinDbCache);
            if (float.IsNaN(cached))
            {
                cached = _settings.Get("LogarithmicVolumeMinDb", -40f);
                Volatile.Write(ref _logarithmicVolumeMinDbCache, cached);
            }
            return cached;
        }
        set
        {
            _settings.Set("LogarithmicVolumeMinDb", value);
            Volatile.Write(ref _logarithmicVolumeMinDbCache, value);
            UseLogarithmicVolumeChanged?.Invoke(this, new EventArgs());
        }
    }

    public WINDOWPLACEMENT? FullMixerWindowPlacement
    {
        get => _settings.Get("FullMixerWindowPlacement", default(WINDOWPLACEMENT?));
        set => _settings.Set("FullMixerWindowPlacement", value);
    }

    public WINDOWPLACEMENT? SettingsWindowPlacement
    {
        get => _settings.Get("SettingsWindowPlacement", default(WINDOWPLACEMENT?));
        set => _settings.Set("SettingsWindowPlacement", value);
    }

    public bool ShowFullMixerWindowOnStartup
    {
        get => _settings.Get("ShowFullMixerWindowOnStartup", false);
        set => _settings.Set("ShowFullMixerWindowOnStartup", value);
    }

    // Settings > Community settings: the "Windows Legacy" submenu (the old sound windows of Windows) in the tray icon's
    // menu. On by default, as before; read each time the menu opens.
    public bool ShowWindowsLegacyMenu
    {
        get => _settings.Get("ShowWindowsLegacyMenu", true);
        set => _settings.Set("ShowWindowsLegacyMenu", value);
    }

    // Settings > Community settings: a device picked in the tray icon's menu ("Default output device", "Default
    // microphone") also becomes the default communications device (calls in Discord, Teams, Zoom). Off by default: as
    // before, only the default device changes. Read on each pick.
    public bool ChangeCommunicationsDeviceWithDefault
    {
        get => _settings.Get("ChangeCommunicationsDeviceWithDefault", false);
        set => _settings.Set("ChangeCommunicationsDeviceWithDefault", value);
    }

    // Settings > Community settings > Volume of new apps (DataModel.Audio.NewAppVolume): an app EarTrumpet sees for the
    // first time starts at this volume instead of 100%. Off by default; the level is a position on the volume slider,
    // in percent, typed in: 1 to 100.
    public const int DefaultNewAppVolumeLevel = 50;
    public const int MinNewAppVolumeLevel = 1;
    public const int MaxNewAppVolumeLevel = 100;

    public bool NewAppVolumeEnabled
    {
        get => _settings.Get("NewAppVolumeEnabled", false);
        set => _settings.Set("NewAppVolumeEnabled", value);
    }

    public int NewAppVolumeLevel
    {
        get => Math.Clamp(_settings.Get("NewAppVolumeLevel", DefaultNewAppVolumeLevel), MinNewAppVolumeLevel, MaxNewAppVolumeLevel);
        set => _settings.Set("NewAppVolumeLevel", Math.Clamp(value, MinNewAppVolumeLevel, MaxNewAppVolumeLevel));
    }

    // The apps EarTrumpet has seen (their AppId), kept whether Volume of new apps is on or not: only an app not in it is new.
    public string[] KnownApps
    {
        get
        {
            try
            {
                return _settings.Get("KnownApps", Array.Empty<string>()) ?? [];
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"AppSettings KnownApps: {ex.Message}");
                return [];
            }
        }
        set => _settings.Set("KnownApps", value);
    }

    public LayoutDensity LayoutDensity
    {
        get
        {
            // Stored as a plain name; a new install, or an unknown/old value, gets Compact.
            var stored = _settings.Get("LayoutDensity", nameof(LayoutDensity.Compact));
            return Enum.TryParse(stored, out LayoutDensity density) && Enum.IsDefined(density) ? density : LayoutDensity.Compact;
        }
        set
        {
            if (LayoutDensity != value)
            {
                _settings.Set("LayoutDensity", value.ToString());
                LayoutDensityChanged?.Invoke(this, value);
            }
        }
    }

    public VisualStyle VisualStyle
    {
        get
        {
            // Until it is picked in Settings, the style matches the installed Windows (Windows 10 or Windows 11).
            var systemStyle = Environment.OSVersion.IsAtLeast(OSVersions.Windows11) ? VisualStyle.Modern : VisualStyle.Classic;
            var stored = _settings.Get("VisualStyle", systemStyle.ToString());
            return Enum.TryParse(stored, out VisualStyle style) && Enum.IsDefined(style) ? style : systemStyle;
        }
        set
        {
            if (VisualStyle != value)
            {
                _settings.Set("VisualStyle", value.ToString());
                VisualStyleChanged?.Invoke(this, value);
            }
        }
    }

    // The volume slider of a muted app or device is drawn in the muted red (filled part and knob) instead of only fading.
    public bool ColorMutedSliders
    {
        get => _settings.Get("ColorMutedSliders", true);
        set
        {
            if (ColorMutedSliders != value)
            {
                _settings.Set("ColorMutedSliders", value);
                ColorMutedSlidersChanged?.Invoke(this, value);
            }
        }
    }

    // Windows 11 style only: how the slider under the cursor is highlighted.
    public SliderHoverStyle SliderHoverStyle
    {
        get
        {
            var stored = _settings.Get("SliderHoverStyle", nameof(SliderHoverStyle.ThickRail));
            return Enum.TryParse(stored, out SliderHoverStyle style) && Enum.IsDefined(style) ? style : SliderHoverStyle.ThickRail;
        }
        set
        {
            if (SliderHoverStyle != value)
            {
                _settings.Set("SliderHoverStyle", value.ToString());
                SliderHoverStyleChanged?.Invoke(this, value);
            }
        }
    }

    // Windows 11 style only: the ring around the slider's accent dot (white in the light theme, dark grey in the dark one).
    // Off by default.
    public bool ShowSliderThumbRing
    {
        get => _settings.Get("ShowSliderThumbRing", false);
        set
        {
            if (ShowSliderThumbRing != value)
            {
                _settings.Set("ShowSliderThumbRing", value);
                ShowSliderThumbRingChanged?.Invoke(this, value);
            }
        }
    }

    public AppTheme AppTheme
    {
        get
        {
            var stored = _settings.Get("AppTheme", nameof(AppTheme.System));
            return Enum.TryParse(stored, out AppTheme theme) && Enum.IsDefined(theme) ? theme : AppTheme.System;
        }
        set
        {
            if (AppTheme != value)
            {
                _settings.Set("AppTheme", value.ToString());
                AppThemeChanged?.Invoke(this, value);
            }
        }
    }

    // Settings > Appearance > Language: Auto or the code of a translation (AppLanguages). The two-language versions
    // stored Russian or English: read as ru-RU and en-US.
    public string Language
    {
        get => AppLanguages.Normalize(_settings.Get("Language", AppLanguages.Auto));
        set => _settings.Set("Language", AppLanguages.Normalize(value));
    }

    // The language has to be picked before anything is loaded (App's static constructor), when the settings aren't
    // created yet: read it straight from the registry, where the portable and desktop versions keep their settings.
    public static string ReadLanguageAtStartup()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\EarTrumpet");
            return AppLanguages.Normalize(key?.GetValue("Language") as string);
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"AppSettings ReadLanguageAtStartup: {ex.Message}");
            return AppLanguages.Auto;
        }
    }

    // Devices and apps hidden from the volume flyout (right-click > Hide); the mixer still shows them, and
    // Settings > Hidden items brings them back. Kept in memory once read, since the flyout asks for every row.
    private List<HiddenFlyoutItem> _hiddenFlyoutItems;

    public IReadOnlyList<HiddenFlyoutItem> HiddenFlyoutItems => _hiddenFlyoutItems ??= LoadHiddenFlyoutItems();

    public bool IsHiddenInFlyout(string id) =>
        !string.IsNullOrEmpty(id) && HiddenFlyoutItems.Any(item => string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase));

    public void HideInFlyout(HiddenFlyoutItemKind kind, string id, string displayName)
    {
        if (string.IsNullOrEmpty(id) || IsHiddenInFlyout(id))
        {
            return;
        }

        SaveHiddenFlyoutItems([.. HiddenFlyoutItems, new HiddenFlyoutItem { Kind = kind, Id = id, DisplayName = displayName }]);
    }

    public void ShowInFlyout(string id)
    {
        if (IsHiddenInFlyout(id))
        {
            SaveHiddenFlyoutItems(HiddenFlyoutItems.Where(item => !string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase)).ToList());
        }
    }

    private List<HiddenFlyoutItem> LoadHiddenFlyoutItems()
    {
        try
        {
            return [.. (_settings.Get("HiddenFlyoutItems", Array.Empty<HiddenFlyoutItem>()) ?? []).Where(item => !string.IsNullOrEmpty(item?.Id))];
        }
        catch (Exception ex)
        {
            // A damaged value must not keep the flyout from opening: show everything instead.
            Trace.WriteLine($"AppSettings LoadHiddenFlyoutItems: {ex.Message}");
            return [];
        }
    }

    private void SaveHiddenFlyoutItems(List<HiddenFlyoutItem> items)
    {
        _hiddenFlyoutItems = items;
        _settings.Set("HiddenFlyoutItems", items.ToArray());
        HiddenFlyoutItemsChanged?.Invoke(this, EventArgs.Empty);
    }

    // Show recording devices (microphones) and the apps using them in the volume flyout.
    public bool ShowRecordingDevices
    {
        get => _settings.Get("ShowRecordingDevices", true);
        set
        {
            if (ShowRecordingDevices != value)
            {
                _settings.Set("ShowRecordingDevices", value);
                ShowRecordingDevicesChanged?.Invoke(this, value);
            }
        }
    }

    // The volume flyout in two columns: playback devices on the left, recording devices (microphones) on the right,
    // instead of the microphones under the playback devices. Only applies while the microphones are shown.
    public bool ShowRecordingDevicesInSeparateColumn
    {
        get => _settings.Get("ShowRecordingDevicesInSeparateColumn", false);
        set
        {
            if (ShowRecordingDevicesInSeparateColumn != value)
            {
                _settings.Set("ShowRecordingDevicesInSeparateColumn", value);
                ShowRecordingDevicesInSeparateColumnChanged?.Invoke(this, value);
            }
        }
    }

    // Background material of the settings window. Mica by default; falls back to a solid color where unsupported.
    public WindowBackdrop WindowBackdrop
    {
        get
        {
            var stored = _settings.Get("WindowBackdrop", nameof(WindowBackdrop.Mica));
            return Enum.TryParse(stored, out WindowBackdrop backdrop) && Enum.IsDefined(backdrop) ? backdrop : WindowBackdrop.Mica;
        }
        set
        {
            if (WindowBackdrop != value)
            {
                _settings.Set("WindowBackdrop", value.ToString());
                WindowBackdropChanged?.Invoke(this, value);
            }
        }
    }

    public Guid TrayIconIdentity
    {
        get
        {
            var id = _settings.Get("TrayIconId", Guid.Empty);
            if (id == Guid.Empty)
            {
                id = Guid.NewGuid();
                _settings.Set("TrayIconId", id);
            }
            return id;
        }
    }
}
