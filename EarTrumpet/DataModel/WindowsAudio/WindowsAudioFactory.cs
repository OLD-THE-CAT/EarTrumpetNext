using EarTrumpet.DataModel.Audio;
using EarTrumpet.DataModel.Audio.Demo;
using EarTrumpet.DataModel.WindowsAudio.Internal;

namespace EarTrumpet.DataModel.WindowsAudio;

public class WindowsAudioFactory
{
    private static IAudioDeviceManager s_playbackDevices;
    private static IAudioDeviceManager s_recordingDevices;

    public static IAudioDeviceManager Create(AudioDeviceKind kind)
    {
        if (kind == AudioDeviceKind.Playback)
        {
            if (s_playbackDevices == null)
            {
                s_playbackDevices = CreateNonSharedDeviceManager(AudioDeviceKind.Playback);
            }
            return s_playbackDevices;
        }
        else
        {
            if (s_recordingDevices == null)
            {
                s_recordingDevices = CreateNonSharedDeviceManager(AudioDeviceKind.Recording);
            }
            return s_recordingDevices;
        }
    }

    // EARTRUMPET_DEMO=1: made-up devices and apps for screenshots (see DemoAudio).
    public static IAudioDeviceManager CreateNonSharedDeviceManager(AudioDeviceKind kind)
    {
        return DemoAudio.IsEnabled ? new DemoAudioDeviceManager(kind) : new AudioDeviceManager(kind);
    }
}
