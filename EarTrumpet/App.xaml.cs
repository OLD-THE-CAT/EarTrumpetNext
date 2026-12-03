using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using EarTrumpet.DataModel.Audio;
using EarTrumpet.DataModel.WindowsAudio;
using EarTrumpet.Diagnosis;
using EarTrumpet.Extensibility;
using EarTrumpet.Extensibility.Hosting;
using EarTrumpet.Extensions;
using EarTrumpet.Interop.Helpers;
using EarTrumpet.UI.Helpers;
using EarTrumpet.UI.ViewModels;
using EarTrumpet.UI.Views;
using Microsoft.Win32;
using Windows.Win32;

namespace EarTrumpet;

public sealed partial class App : IDisposable
{
    public static bool IsShuttingDown
    {
        get; private set;
    }
    public static bool HasIdentity
    {
        get; private set;
    }
    public static bool HasDevIdentity
    {
        get; private set;
    }
    public static string PackageName
    {
        get; private set;
    }
    // Name of this modified build (OLD_THE_CAT), shown in window titles, the About page and the tray tooltip.
    public const string ProductName = "EarTrumpet Next";

    // Where EarTrumpet Next lives: the About page and the welcome window link here (website, feedback, privacy policy).
    public const string RepositoryUrl = "https://github.com/OLD-THE-CAT/EarTrumpetNext";

    // The language of the windows and menus (Settings > Appearance > Language; Auto: the language of Windows if there is
    // a translation for it, English otherwise; see AppLanguages). Set before anything is loaded, so every text comes from
    // the same language; changing it takes a restart. Only the language changes: numbers and dates keep the Windows
    // regional format. EARTRUMPET_LANGUAGE=<code or language> (ru, en, de-DE, ar…) overrides the setting (screenshots, tests).
    public static string LanguageAtStartup { get; } = AppSettings.ReadLanguageAtStartup();

    static App()
    {
        var requested = Environment.GetEnvironmentVariable("EARTRUMPET_LANGUAGE");
        var language = AppLanguages.Resolve(string.IsNullOrEmpty(requested) ? LanguageAtStartup : requested, CultureInfo.CurrentUICulture);
        var culture = CultureInfo.GetCultureInfo(language);
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }

    public static Version PackageVersion
    {
        get; private set;
    }
    public static TimeSpan Duration => s_appTimer.Elapsed;

    public FlyoutWindow FlyoutWindow
    {
        get; private set;
    }
    public DeviceCollectionViewModel CollectionViewModel
    {
        get; private set;
    }

    private static readonly Stopwatch s_appTimer = Stopwatch.StartNew();
    private FlyoutViewModel _flyoutViewModel;

    private ShellNotifyIcon _trayIcon;
    private readonly MouseWheelAccumulator _trayIconWheel = new();
    private WindowHolder _mixerWindow;
    private WindowHolder _settingsWindow;
    private ErrorReporter _errorReporter;

    public static AppSettings Settings
    {
        get; private set;
    }

    private void OnAppStartup(object sender, StartupEventArgs e)
    {
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;

        Exit += (_, __) => IsShuttingDown = true;
        HasIdentity = PackageHelper.CheckHasIdentity();
        HasDevIdentity = PackageHelper.HasDevIdentity();
        PackageVersion = PackageHelper.GetVersion(HasIdentity);
        PackageName = PackageHelper.GetFamilyName(HasIdentity);

        Settings = new AppSettings();
        _errorReporter = new ErrorReporter();

        WaitForRestartingInstance(e.Args);
        if (SingleInstanceAppMutex.TakeExclusivity())
        {
            Exit += (_, __) => SingleInstanceAppMutex.ReleaseExclusivity();

            try
            {
                NotifyOnMissingStartupPolicies();
                ContinueStartup();
            }
            catch (Exception ex) when (IsCriticalFontLoadFailure(ex))
            {
                ErrorReporter.LogWarning(ex);
                OnCriticalFontLoadFailure();
            }
        }
        else
        {
            Shutdown();
        }
    }

    private void ContinueStartup()
    {
        ((UI.Themes.Manager)Resources["ThemeManager"]).Load();

        // Settings > Appearance > Theme: applied before any window exists, and live when it changes.
        DataModel.SystemSettings.ThemeOverride = ToThemeOverride(Settings.AppTheme);
        Settings.AppThemeChanged += (_, theme) =>
        {
            DataModel.SystemSettings.ThemeOverride = ToThemeOverride(theme);
            UI.Themes.Manager.Current.NotifyThemeChanged();
        };

        // Apply the row/icon sizes before any window is created, and live whenever the setting changes.
        LayoutDensityHelper.Apply(Settings.LayoutDensity);
        Settings.LayoutDensityChanged += (_, density) => LayoutDensityHelper.Apply(density);
        UI.Themes.Manager.Current.IsModernStyle = Settings.VisualStyle == VisualStyle.Modern;
        Settings.VisualStyleChanged += (_, style) => UI.Themes.Manager.Current.IsModernStyle = style == VisualStyle.Modern;
        UI.Themes.Manager.Current.ShowSliderThumbRing = Settings.ShowSliderThumbRing;
        Settings.ShowSliderThumbRingChanged += (_, show) => UI.Themes.Manager.Current.ShowSliderThumbRing = show;
        UI.Themes.Manager.Current.SliderHoverStyle = Settings.SliderHoverStyle;
        Settings.SliderHoverStyleChanged += (_, style) => UI.Themes.Manager.Current.SliderHoverStyle = style;

        var deviceManager = WindowsAudioFactory.Create(AudioDeviceKind.Playback);
        deviceManager.Loaded += (_, __) => CompleteStartup();
        CollectionViewModel = new DeviceCollectionViewModel(deviceManager, Settings);
        // Settings > Community settings > Volume of new apps; also keeps the list of the apps EarTrumpet has seen. Lives as
        // long as the device list it listens to.
        _ = new NewAppVolume(deviceManager, Settings);

        _trayIcon = new ShellNotifyIcon(new TaskbarIconSource(CollectionViewModel, Settings), Settings.TrayIconIdentity);
        Exit += (_, __) => _trayIcon.IsVisible = false;
        CollectionViewModel.TrayPropertyChanged += () => UpdateTrayTooltip();

        // The microphones are loaded at startup even when the flyout doesn't show them: the tray menu's "Default
        // microphone" lists them, and they load in the background, so creating them on the first right-click would show
        // an empty list.
        GetRecordingCollectionViewModel();
        _flyoutViewModel = new FlyoutViewModel(CollectionViewModel, () => _trayIcon.SetFocus(), Settings, GetRecordingCollectionViewModel);
        FlyoutWindow = new FlyoutWindow(_flyoutViewModel);
        // Initialize the FlyoutWindow last because its Show/Hide cycle will pump messages, causing UI frames
        // to be executed, breaking the assumption that startup is complete.
        FlyoutWindow.Initialize();

        // listen for user session change
        // When user come back after user switch, do some workaround for issue of losing audio sessions
        SystemEvents.SessionSwitch += SystemEvents_SessionSwitch;
        Exit += (_, __) => SystemEvents.SessionSwitch -= SystemEvents_SessionSwitch;

        // Audio sessions can also be invalidated across sleep/hibernate, so resync the same way after resume.
        SystemEvents.PowerModeChanged += SystemEvents_PowerModeChanged;
        Exit += (_, __) => SystemEvents.PowerModeChanged -= SystemEvents_PowerModeChanged;
    }

    private void SystemEvents_SessionSwitch(object sender, SessionSwitchEventArgs e)
    {
        Trace.WriteLine($"Detected User Session Switch: {e.Reason}");
        if (e.Reason == SessionSwitchReason.ConsoleConnect)
        {
            var devManager = WindowsAudioFactory.Create(AudioDeviceKind.Playback);
            devManager.RefreshAllDevices();
        }
    }

    private void SystemEvents_PowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        Trace.WriteLine($"Detected Power Mode Change: {e.Mode}");
        if (e.Mode == PowerModes.Resume)
        {
            var devManager = WindowsAudioFactory.Create(AudioDeviceKind.Playback);
            devManager.RefreshAllDevices();
        }
    }

    private void CompleteStartup()
    {
        // The built-in Actions add-on (Settings > Actions) is loaded in every build; the original loaded it only in
        // developer builds (HasDevIdentity), so its hotkeys and automation were out of reach.
        AddonManager.Load(shouldLoadInternalAddons: true);
        Exit += (_, __) => AddonManager.Shutdown();
#if DEBUG
        DebugHelpers.Add();
#endif
        _mixerWindow = new WindowHolder(CreateMixerExperience);
        _settingsWindow = new WindowHolder(CreateSettingsExperience);

        Settings.FlyoutHotkeyTyped += () => _flyoutViewModel.OpenFlyout(InputType.Keyboard);
        Settings.MixerHotkeyTyped += () => _mixerWindow.OpenOrClose();
        Settings.SettingsHotkeyTyped += () => _settingsWindow.OpenOrBringToFront();
        Settings.AbsoluteVolumeUpHotkeyTyped += AbsoluteVolumeIncrement;
        Settings.AbsoluteVolumeDownHotkeyTyped += AbsoluteVolumeDecrement;
        Settings.RegisterHotkeys();
        Settings.UseLogarithmicVolumeChanged += (_, __) => UpdateTrayTooltip();

        _trayIcon.PrimaryInvoke += (_, type) => _flyoutViewModel.OpenFlyout(type);
        _trayIcon.SecondaryInvoke += (_, args) => _trayIcon.ShowContextMenu(GetTrayContextMenuItems(), args.Point);
        _trayIcon.TertiaryInvoke += (_, __) => CollectionViewModel.Default?.ToggleMute.Execute(null);
        _trayIcon.Scrolled += TrayIconScrolled;
        _trayIcon.SetTooltip(CollectionViewModel.GetTrayToolTip());
        _trayIcon.IsVisible = true;

        DisplayFirstRunExperience();
        ShowFullMixerWindowIfConfigured();

        // Portable build: if the autostart shortcut points at a folder this copy was moved out of, repoint it.
        if (!HasIdentity)
        {
            AutostartHelper.RepairIfMoved();
        }
    }

    private void ShowFullMixerWindowIfConfigured()
    {
        if (Settings.ShowFullMixerWindowOnStartup)
        {
            _mixerWindow.OpenOrBringToFront();
        }
    }

    private void UpdateTrayTooltip()
    {
        _trayIcon.SetTooltip(CollectionViewModel.GetTrayToolTip());

        var hWndTray = WindowsTaskbar.GetTrayToolbarWindowHwnd();
        unsafe
        {
            var hWndTooltip = PInvoke.SendMessage(new HWND(hWndTray.ToPointer()), PInvoke.TB_GETTOOLTIPS, default, default);
            PInvoke.SendMessage(new HWND(hWndTooltip.Value.ToPointer()), PInvoke.TTM_POPUP, default, default);
        }
    }

    private void TrayIconScrolled(object _, int wheelDelta)
    {
        if (Settings.UseScrollWheelInTray && (!Settings.UseGlobalMouseWheelHook || _flyoutViewModel.State == FlyoutViewState.Hidden))
        {
            var notches = _trayIconWheel.AddDelta(wheelDelta);
            if (notches != 0)
            {
                CollectionViewModel.Default?.IncrementVolume(notches * VolumeStep.OfVolume(isRecording: false));
            }
        }
    }

    private const string RestartAfterArgument = "--restart-after=";

    // Starts a new EarTrumpet Next and exits (Settings > Appearance > Language). The new one waits until this one is gone:
    // only one can run at a time, and it needs this one's tray icon removed.
    public static void Restart()
    {
        Trace.WriteLine("App Restart");
        try
        {
            using (Process.Start(new ProcessStartInfo(Environment.ProcessPath, $"{RestartAfterArgument}{Environment.ProcessId}") { UseShellExecute = false }))
            {
            }
        }
        catch (Exception ex)
        {
            // Stay open rather than leave the user without EarTrumpet.
            Trace.WriteLine($"App Restart failed: {ex}");
            return;
        }
        Current.Shutdown();
    }

    private static void WaitForRestartingInstance(string[] args)
    {
        var argument = args.FirstOrDefault(a => a.StartsWith(RestartAfterArgument, StringComparison.Ordinal));
        if (argument != null && int.TryParse(argument.AsSpan(RestartAfterArgument.Length), out var processId))
        {
            try
            {
                using var previous = Process.GetProcessById(processId);
                previous.WaitForExit(10000);
            }
            catch (ArgumentException)
            {
                // Already gone.
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"App WaitForRestartingInstance: {ex.Message}");
            }
        }
    }

    private static void DisplayFirstRunExperience()
    {
        if (!Settings.HasShownFirstRun
#if DEBUG
            || Keyboard.IsKeyDown(Key.LeftCtrl)
#endif
            )
        {
            Trace.WriteLine($"App DisplayFirstRunExperience Showing welcome dialog");
            Settings.HasShownFirstRun = true;

            var dialog = new WelcomeWindow(new WelcomeViewModel());
            dialog.Show();
            dialog.RaiseWindow();
        }
    }

    private static bool IsCriticalFontLoadFailure(Exception ex)
    {
        return ex.StackTrace.Contains("MS.Internal.Text.TextInterface.FontFamily.GetFirstMatchingFont") ||
               ex.StackTrace.Contains("MS.Internal.Text.Line.Format");
    }

    private static void OnCriticalFontLoadFailure()
    {
        Trace.WriteLine($"App OnCriticalFontLoadFailure");

        new Thread(() =>
        {
            if (MessageBox.Show(
                EarTrumpet.Properties.Resources.CriticalFailureFontLookupHelpText,
                EarTrumpet.Properties.Resources.CriticalFailureDialogHeaderText,
                MessageBoxButton.OKCancel,
                MessageBoxImage.Error,
                MessageBoxResult.OK) == MessageBoxResult.OK)
            {
                Trace.WriteLine($"App OnCriticalFontLoadFailure OK");
                ProcessHelper.StartNoThrow("https://eartrumpet.app/jmp/fixfonts");
            }
            Environment.Exit(0);
        }).Start();

        // Stop execution because callbacks to the UI thread will likely cause another cascading font error.
        new AutoResetEvent(false).WaitOne();
    }

    private static bool IsAnyStartupPolicyMissing()
    {
        Trace.WriteLine($"App IsAnyStartupPolicyMissing");

        try
        {
            var registryPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System";
            using var key = Registry.LocalMachine.OpenSubKey(registryPath);
            if (key == null)
            {
                return true;
            }

            var dwords = new[] {
                "EnableFullTrustStartupTasks",
                "EnableUwpStartupTasks",
                "SupportFullTrustStartupTasks",
                "SupportUwpStartupTasks"
            };

            foreach (var dword in dwords)
            {
                // Warning: RegistryKey.GetValue returns int for DWORDs

                var value = key.GetValue(dword);
                if (value == null || value.GetType() != typeof(int))
                {
                    Trace.WriteLine($"Missing or invalid: {dword}");
                    return true;
                }
            }
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"Exception: {ex}");
        }

        return false;
    }

    private static void NotifyOnMissingStartupPolicies()
    {
        if (!IsAnyStartupPolicyMissing())
        {
            return;
        }

        new Thread(() =>
        {
            if (MessageBox.Show(
                EarTrumpet.Properties.Resources.MissingPoliciesHelpText,
                EarTrumpet.Properties.Resources.MissingPoliciesDialogHeaderText,
                MessageBoxButton.OKCancel,
                MessageBoxImage.Warning,
                MessageBoxResult.OK) == MessageBoxResult.OK)
            {
                Trace.WriteLine($"App NotifyOnMissingStartupPolicies OK");
                ProcessHelper.StartNoThrow("https://eartrumpet.app/jmp/fixstartup");
            }
        }).Start();
    }

    // A submenu of the tray menu ("Default output device ▸", "Default microphone ▸"): the devices by name, the default
    // one checked; a click makes it the default (multimedia role; the communications device is left as it is). Every
    // device is listed, also ones hidden from the flyout; the microphones whether or not the flyout shows them.
    private static ContextMenuItem GetDefaultDeviceMenu(DeviceCollectionViewModel devices, string title, string noDevicesText, Geometry icon)
    {
        var items = devices.AllDevices.OrderBy(x => x.DisplayName).Select(dev => new ContextMenuItem
        {
            DisplayName = dev.DisplayName,
            IsChecked = dev.Id == devices.Default?.Id,
            Command = new RelayCommand(() => dev.MakeDefaultDevice()),
        }).ToList();

        if (items.Count == 0)
        {
            items.Add(new ContextMenuItem
            {
                DisplayName = noDevicesText,
                IsEnabled = false,
            });
        }

        return new ContextMenuItem
        {
            DisplayName = title,
            Children = items,
            Icon = icon,
        };
    }

    private List<ContextMenuItem> GetTrayContextMenuItems()
    {
        // The output devices and the microphones each in a submenu of their own (they used to be listed at the top),
        // with the speaker and microphone icons of Fluent UI System Icons (UI\Icons\FluentIcons.xaml).
        var ret = new List<ContextMenuItem>
        {
            GetDefaultDeviceMenu(CollectionViewModel, EarTrumpet.Properties.Resources.DefaultOutputDeviceMenuText, EarTrumpet.Properties.Resources.ContextMenuNoDevices,
                (Geometry)FindResource("FluentIcon.Speaker2_20")),
            GetDefaultDeviceMenu(GetRecordingCollectionViewModel(), EarTrumpet.Properties.Resources.DefaultMicrophoneMenuText, EarTrumpet.Properties.Resources.ContextMenuNoRecordingDevices,
                (Geometry)FindResource("FluentIcon.Mic_20")),
        };

        ret.Add(new ContextMenuSeparator());

        // "Windows Legacy ▸" unless turned off in Settings > Community settings
        if (Settings.ShowWindowsLegacyMenu)
        {
            ret.AddRange(
                [
                    new ContextMenuItem
                    {
                        DisplayName = EarTrumpet.Properties.Resources.WindowsLegacyMenuText,
                        Icon = (Geometry)FindResource("FluentIcon.WindowWrench_20"),
                        Children =
                        [
                            new() { DisplayName = EarTrumpet.Properties.Resources.LegacyVolumeMixerText, Command =  new RelayCommand(LegacyControlPanelHelper.StartLegacyAudioMixer) },
                            new() { DisplayName = EarTrumpet.Properties.Resources.PlaybackDevicesText, Command = new RelayCommand(() => LegacyControlPanelHelper.Open("playback")) },
                            new() { DisplayName = EarTrumpet.Properties.Resources.RecordingDevicesText, Command = new RelayCommand(() => LegacyControlPanelHelper.Open("recording")) },
                            new() { DisplayName = EarTrumpet.Properties.Resources.SoundsControlPanelText, Command = new RelayCommand(() => LegacyControlPanelHelper.Open("sounds")) },
                            new() { DisplayName = EarTrumpet.Properties.Resources.OpenSoundSettingsText, Command = new RelayCommand(() => SettingsPageHelper.Open("sound")) },
                            new() {
                                DisplayName = Environment.OSVersion.IsAtLeast(OSVersions.Windows11) ?
                                    EarTrumpet.Properties.Resources.OpenAppsVolume_Windows11_Text
                                    : EarTrumpet.Properties.Resources.OpenAppsVolume_Windows10_Text, Command = new RelayCommand(() => SettingsPageHelper.Open("apps-volume")) },
                        ],
                    },
                    new ContextMenuSeparator(),
                ]);
        }

        var addonItems = AddonManager.Host.TrayContextMenuItems?.OrderBy(x => x.NotificationAreaContextMenuItems.FirstOrDefault()?.DisplayName).SelectMany(ext => ext.NotificationAreaContextMenuItems);
        if (addonItems != null && addonItems.Any())
        {
            ret.AddRange(addonItems);
            ret.Add(new ContextMenuSeparator());
        }

        ret.AddRange(
            [
                new() { DisplayName = EarTrumpet.Properties.Resources.TrayMenuMixerText, Command = new RelayCommand(_mixerWindow.OpenOrBringToFront), Icon = (Geometry)FindResource("FluentIcon.Options_20") },
                new() { DisplayName = EarTrumpet.Properties.Resources.TrayMenuSettingsText, Command = new RelayCommand(_settingsWindow.OpenOrBringToFront), Icon = (Geometry)FindResource("FluentIcon.Settings_20") },
                new() { DisplayName = EarTrumpet.Properties.Resources.ContextMenuExitTitle, Command = new RelayCommand(Shutdown), Icon = (Geometry)FindResource("FluentIcon.ArrowExit_20") },
            ]);
        return ret;
    }

    private Window CreateSettingsExperience()
    {
        var defaultCategory = new SettingsCategoryViewModel(
            EarTrumpet.Properties.Resources.SettingsCategoryTitle,
            "\xE71D",
            EarTrumpet.Properties.Resources.SettingsDescriptionText,
            null,
            [
                new EarTrumpetAppearanceSettingsPageViewModel(Settings),
                new EarTrumpetMouseSettingsPageViewModel(Settings),
                new EarTrumpetCommunitySettingsPageViewModel(Settings),
                new EarTrumpetHiddenItemsPageViewModel(Settings),
                new EarTrumpetShortcutsPageViewModel(Settings),
                new EarTrumpetAboutPageViewModel(_errorReporter.DisplayDiagnosticData, Settings)
            ]);

        var allCategories = new List<SettingsCategoryViewModel>
        {
            defaultCategory
        };

        if (AddonManager.Host.SettingsItems != null)
        {
            allCategories.AddRange(AddonManager.Host.SettingsItems.Select(CreateAddonSettingsPage));
        }

        var viewModel = new SettingsViewModel(EarTrumpet.Properties.Resources.SettingsWindowText, allCategories);
        return new SettingsWindow { DataContext = viewModel };
    }

    private static SettingsCategoryViewModel CreateAddonSettingsPage(IEarTrumpetAddonSettingsPage addonSettingsPage)
    {
        var addon = (EarTrumpetAddon)addonSettingsPage;
        var category = addonSettingsPage.GetSettingsCategory();

        if (!addon.IsInternal())
        {
            category.Pages.Add(new AddonAboutPageViewModel(addon));
        }
        return category;
    }

    // Microphones for the flyout, created the first time they are shown. Kept apart from CollectionViewModel,
    // which the tray icon, the volume hotkeys and the mouse wheel act on.
    private DeviceCollectionViewModel _recordingCollectionViewModel;
    private DeviceCollectionViewModel GetRecordingCollectionViewModel() =>
        _recordingCollectionViewModel ??= new DeviceCollectionViewModel(WindowsAudioFactory.Create(AudioDeviceKind.Recording), Settings);

    private static bool? ToThemeOverride(AppTheme theme) => theme switch
    {
        AppTheme.Light => true,
        AppTheme.Dark => false,
        _ => null,
    };

    private Window CreateMixerExperience() => new FullWindow { DataContext = new FullWindowViewModel(CollectionViewModel) };

    public void Dispose()
    {
        _errorReporter.Dispose();
        _trayIcon.Dispose();
    }

    private void AbsoluteVolumeIncrement()
    {
        var step = VolumeStep.OfVolume(isRecording: false);
        foreach (var device in CollectionViewModel.AllDevices.Where(d => !d.IsMuted || d.IsAbsMuted))
        {
            device.IsAbsMuted = false;
            device.IncrementVolume(step);
        }
    }

    private void AbsoluteVolumeDecrement()
    {
        var step = VolumeStep.OfVolume(isRecording: false);
        // The bottom of the scale, where a device gets muted: 0%, or the logarithmic scale's minimum (in dB the volume
        // is never above 0, so "<= 0" marked every device as muted by this hotkey on that scale).
        var bottom = Settings.UseLogarithmicVolume ? Settings.LogarithmicVolumeMinDb : 0;
        foreach (var device in CollectionViewModel.AllDevices.Where(d => !d.IsMuted))
        {
            var wasMuted = device.IsMuted;
            device.Volume -= step;

            if (!wasMuted == (device.Volume <= bottom))
            {
                device.IsAbsMuted = true;
            }
        }
    }
}
