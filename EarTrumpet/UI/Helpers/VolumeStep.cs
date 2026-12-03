namespace EarTrumpet.UI.Helpers;

/// <summary>
///     How much one mouse wheel notch, or one press of the "Increase/Decrease volume for all devices" hotkeys, changes
///     the volume (Settings > Mouse, typed in percent, 2 by default): a share of the slider's length, set separately for
///     playback (speakers, headphones and their apps) and for microphones (and the apps using them). On the linear scale that is percent; on the
///     logarithmic scale it is the same share of the scale's range in dB (2% of -40...0 dB is 0.8 dB), so a notch moves
///     the knob equally far on both scales. The arrow keys keep their fixed 1 (10 with Ctrl) for fine changes.
/// </summary>
internal static class VolumeStep
{
    // One step over a slider (or a volume) that goes from minimum to maximum.
    public static double Of(bool isRecording, double minimum, double maximum) =>
        Percent(isRecording) * (maximum - minimum) / 100;

    // One step in the units of a device's or app's Volume: percent, or dB on the logarithmic scale.
    public static float OfVolume(bool isRecording) => App.Settings.UseLogarithmicVolume
        ? (float)Of(isRecording, App.Settings.LogarithmicVolumeMinDb, 0)
        : (float)Of(isRecording, 0, 100);

    private static int Percent(bool isRecording) =>
        isRecording ? App.Settings.RecordingVolumeStep : App.Settings.PlaybackVolumeStep;
}
