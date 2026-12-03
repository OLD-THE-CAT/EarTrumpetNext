using EarTrumpet.DataModel.Audio;
using Windows.Win32.Media.Audio;

namespace EarTrumpet.DataModel.WindowsAudio;

public interface IAudioDeviceManagerWindowsAudio
{
    void SetDefaultDevice(IAudioDevice device, ERole role);
    IAudioDevice GetDefaultDevice(ERole role);
    void SetDefaultEndPoint(string id, uint processId);
    string GetDefaultEndPoint(uint processId);
    // The name of any endpoint of this kind by its id, also one that is unplugged or not present (for the Move menu);
    // null when Windows doesn't know the id.
    string GetDeviceDisplayName(string id);
    void MoveHiddenAppsToDevice(string appId, string deviceId);
    void UnhideSessionsForProcessId(string deviceId, uint processId);
}
