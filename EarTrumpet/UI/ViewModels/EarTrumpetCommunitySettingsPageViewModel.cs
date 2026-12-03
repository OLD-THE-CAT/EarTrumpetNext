using EarTrumpet.Diagnosis;
using EarTrumpet.Interop.Helpers;
using System;
using System.Globalization;
using System.Windows;

namespace EarTrumpet.UI.ViewModels;

public class EarTrumpetCommunitySettingsPageViewModel : SettingsPageViewModel
{
    private readonly AppSettings _settings;

    // The Store build starts through its package StartupTask; the shortcut toggle is for the unpackaged/portable build.
    public bool IsAutostartSupported => !App.HasIdentity;

    // Read straight from the Startup folder, so it also reflects changes made in Explorer or Task Manager.
    public bool RunAtStartup
    {
        get => IsAutostartSupported && AutostartHelper.IsEnabled();
        set
        {
            try
            {
                if (value)
                {
                    AutostartHelper.Enable();
                }
                else
                {
                    AutostartHelper.Disable();
                }
            }
            catch (Exception ex)
            {
                ErrorReporter.LogWarning(ex);
            }
            RaisePropertyChanged(nameof(RunAtStartup));
        }
    }
    public bool UseLogarithmicVolume
    {
        get => _settings.UseLogarithmicVolume;
        set
        {
            if (_settings.UseLogarithmicVolume != value)
            {
                _settings.UseLogarithmicVolume = value;
                RaisePropertyChanged(nameof(UseLogarithmicVolume));
            }
        }
    }

    public double LogarithmicVolumeMinDb
    {
        get => _settings.LogarithmicVolumeMinDb;
        set
        {
            if (_settings.LogarithmicVolumeMinDb != (float)value)
            {
                _settings.LogarithmicVolumeMinDb = (float)value;
                RaisePropertyChanged(nameof(LogarithmicVolumeMinDb));
            }
        }
    }

    public bool ShowFullMixerWindowOnStartup
    {
        get => _settings.ShowFullMixerWindowOnStartup;
        set => _settings.ShowFullMixerWindowOnStartup = value;
    }

    public bool ShowWindowsLegacyMenu
    {
        get => _settings.ShowWindowsLegacyMenu;
        set => _settings.ShowWindowsLegacyMenu = value;
    }

    public bool ChangeCommunicationsDeviceWithDefault
    {
        get => _settings.ChangeCommunicationsDeviceWithDefault;
        set => _settings.ChangeCommunicationsDeviceWithDefault = value;
    }

    // Volume of new apps (DataModel.Audio.NewAppVolume): on or off, and the volume they start at, typed in percent like
    // the volume step: every keystroke that makes 1 or more is saved (above 100 saves 100); an empty box or 0 stays as
    // typed until the box loses focus, then it shows the saved level again.
    public bool NewAppVolumeEnabled
    {
        get => _settings.NewAppVolumeEnabled;
        set
        {
            if (_settings.NewAppVolumeEnabled != value)
            {
                _settings.NewAppVolumeEnabled = value;
                RaisePropertyChanged(nameof(NewAppVolumeEnabled));
            }
        }
    }

    private string _typedNewAppVolumeLevel;

    public string NewAppVolumeLevelText
    {
        get => _typedNewAppVolumeLevel ?? _settings.NewAppVolumeLevel.ToString(CultureInfo.CurrentCulture);
        set
        {
            _typedNewAppVolumeLevel = value;
            if (!string.IsNullOrEmpty(value) && long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var level) && level >= AppSettings.MinNewAppVolumeLevel)
            {
                _settings.NewAppVolumeLevel = (int)Math.Min(level, AppSettings.MaxNewAppVolumeLevel);
            }
        }
    }

    public void OnNewAppVolumeLevelLostFocus(object sender, RoutedEventArgs e)
    {
        _typedNewAppVolumeLevel = null;
        RaisePropertyChanged(nameof(NewAppVolumeLevelText));
    }

    // Microphones (recording devices) and the apps using them in the volume flyout.
    public bool ShowRecordingDevices
    {
        get => _settings.ShowRecordingDevices;
        set
        {
            if (_settings.ShowRecordingDevices != value)
            {
                _settings.ShowRecordingDevices = value;
                RaisePropertyChanged(nameof(ShowRecordingDevices));
            }
        }
    }

    public bool ShowRecordingDevicesInSeparateColumn
    {
        get => _settings.ShowRecordingDevicesInSeparateColumn;
        set
        {
            if (_settings.ShowRecordingDevicesInSeparateColumn != value)
            {
                _settings.ShowRecordingDevicesInSeparateColumn = value;
                RaisePropertyChanged(nameof(ShowRecordingDevicesInSeparateColumn));
            }
        }
    }

    public EarTrumpetCommunitySettingsPageViewModel(AppSettings settings) : base(null)
    {
        _settings = settings;
        Title = Properties.Resources.CommunitySettingsPageText;
        Glyph = "\xE902";

        var terms = new System.Collections.Generic.List<SettingsSearchTerm>();
        if (IsAutostartSupported)
        {
            terms.Add(new(Properties.Resources.SettingsRunAtStartup));
        }
        terms.Add(new(Properties.Resources.SettingsUseLogarithmicVolume));
        terms.Add(new(Properties.Resources.SettingsLogarithmicScaleMinimum, "dB"));
        terms.Add(new(Properties.Resources.SettingsShowFullMixerWindowOnStartup));
        terms.Add(new(Properties.Resources.SettingsShowWindowsLegacyMenuText, $"{Properties.Resources.SettingsShowWindowsLegacyMenuDescription} {Properties.Resources.WindowsLegacyMenuText}"));
        terms.Add(new(Properties.Resources.SettingsChangeCommunicationsDeviceText, Properties.Resources.SettingsChangeCommunicationsDeviceDescription));
        terms.Add(new(Properties.Resources.SettingsNewAppVolumeText, Properties.Resources.SettingsNewAppVolumeDescription));
        terms.Add(new(Properties.Resources.SettingsShowRecordingDevicesText, Properties.Resources.SettingsShowRecordingDevicesDescription));
        terms.Add(new(Properties.Resources.SettingsRecordingDevicesSeparateColumnText, Properties.Resources.SettingsRecordingDevicesSeparateColumnDescription));
        SearchTerms = terms;
    }
}