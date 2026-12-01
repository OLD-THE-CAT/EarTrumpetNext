using EarTrumpet.Diagnosis;
using EarTrumpet.Interop.Helpers;
using System;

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
        terms.Add(new(Properties.Resources.SettingsShowRecordingDevicesText, Properties.Resources.SettingsShowRecordingDevicesDescription));
        terms.Add(new(Properties.Resources.SettingsRecordingDevicesSeparateColumnText, Properties.Resources.SettingsRecordingDevicesSeparateColumnDescription));
        SearchTerms = terms;
    }
}