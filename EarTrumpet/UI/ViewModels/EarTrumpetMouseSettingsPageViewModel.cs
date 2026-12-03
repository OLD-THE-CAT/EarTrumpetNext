using System.Globalization;
using System.Windows;

namespace EarTrumpet.UI.ViewModels;

public class EarTrumpetMouseSettingsPageViewModel : SettingsPageViewModel
{
    public bool UseScrollWheelInTray
    {
        get => _settings.UseScrollWheelInTray;
        set => _settings.UseScrollWheelInTray = value;
    }

    public bool UseGlobalMouseWheelHook
    {
        get => _settings.UseGlobalMouseWheelHook;
        set => _settings.UseGlobalMouseWheelHook = value;
    }

    // The volume steps, typed in percent (digits only, see TextBoxEx.DigitsOnly). Every keystroke that makes a number of
    // at least 1 is saved at once (above 100 saves 100), so the wheel uses it even while the box still has focus; an empty
    // box or 0 is kept as typed until the box loses focus, then the box shows the saved step again (OnVolumeStepLostFocus).
    // While typing, the box shows what was typed (WPF reads the value back after each keystroke).
    private string _typedPlaybackStep;
    private string _typedRecordingStep;

    public string PlaybackVolumeStepText
    {
        get => _typedPlaybackStep ?? _settings.PlaybackVolumeStep.ToString(CultureInfo.CurrentCulture);
        set
        {
            _typedPlaybackStep = value;
            if (TryParseStep(value, out var step))
            {
                _settings.PlaybackVolumeStep = step;
            }
        }
    }

    public string RecordingVolumeStepText
    {
        get => _typedRecordingStep ?? _settings.RecordingVolumeStep.ToString(CultureInfo.CurrentCulture);
        set
        {
            _typedRecordingStep = value;
            if (TryParseStep(value, out var step))
            {
                _settings.RecordingVolumeStep = step;
            }
        }
    }

    public void OnVolumeStepLostFocus(object sender, RoutedEventArgs e)
    {
        _typedPlaybackStep = null;
        _typedRecordingStep = null;
        RaisePropertyChanged(nameof(PlaybackVolumeStepText));
        RaisePropertyChanged(nameof(RecordingVolumeStepText));
    }

    private static bool TryParseStep(string text, out int step)
    {
        // Digits only: a long string of them is above the maximum, not an error
        step = 0;
        if (string.IsNullOrEmpty(text) || !long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value) || value < AppSettings.MinVolumeStep)
        {
            return false;
        }
        step = (int)System.Math.Min(value, AppSettings.MaxVolumeStep);
        return true;
    }

    private readonly AppSettings _settings;

    public EarTrumpetMouseSettingsPageViewModel(AppSettings settings) : base(null)
    {
        _settings = settings;
        Title = Properties.Resources.MouseSettingsPageText;
        Glyph = "\xE962";

        SearchTerms =
        [
            new(Properties.Resources.SettingsUseScrollWheelInTray),
            new(Properties.Resources.SettingsUseGlobalMouseWheelHook),
            new(Properties.Resources.SettingsPlaybackVolumeStepText, Properties.Resources.SettingsPlaybackVolumeStepDescription),
            new(Properties.Resources.SettingsRecordingVolumeStepText, Properties.Resources.SettingsRecordingVolumeStepDescription),
        ];
    }
}
