using EarTrumpet.DataModel.Audio;
using System.Collections.Generic;

namespace EarTrumpet.DataModel.WindowsAudio;

public interface IAudioDeviceWindowsAudio : IAudioDevice
{
    IEnumerable<IAudioDeviceChannel> Channels { get; }
    string EnumeratorName { get; }
    string InterfaceName { get; }
    string DeviceDescription { get; }

    // What kind of device it is (Windows' form factor): the tray icon "By device type" shows it.
    AudioDeviceType DeviceType { get; }
}

// The kinds of output device the tray icon tells apart, from Windows' PKEY_AudioEndpoint_FormFactor (EndpointFormFactor):
// headphones; a headset or a handset (with a microphone); a display's speakers (HDMI, DisplayPort); everything else
// (speakers, line out, S/PDIF, a remote or unknown device) counts as speakers.
public enum AudioDeviceType
{
    Speakers,
    Headphones,
    Headset,
    Display,
}
