using EarTrumpet.DataModel.Audio;
using System.Linq;

namespace EarTrumpet.Actions.DataModel.Serialization;

public class Device
{
    public string Id { get; set; }

    public string Kind { get; set; }

    // The device's name when it was picked. Windows sometimes gives a device a new id (after a restart, a driver
    // update), and an action kept only the id stopped finding it (original EarTrumpet issue #1712): a device that
    // isn't found by its id is found by this name. Missing in actions saved before.
    public string Name { get; set; }

    // The device this refers to among the manager's devices: by id, else by name.
    public IAudioDevice Find(IAudioDeviceManager manager) =>
        manager.Devices.FirstOrDefault(d => d.Id == Id) ??
        (string.IsNullOrEmpty(Name) ? null : manager.Devices.FirstOrDefault(d => d.DisplayName == Name));

    // Whether this refers to the given device: its id, or its name when no device has the id any more. By name only a
    // device of the same kind: a Bluetooth headset's speakers and microphone often share one name, and a trigger on
    // the speakers must not fire for the microphone.
    public bool Matches(IAudioDevice device) =>
        device != null && (device.Id == Id || (device.Parent != null &&
            (string.IsNullOrEmpty(Kind) || device.Parent.Kind == Kind) && Find(device.Parent)?.Id == device.Id));

    public override int GetHashCode()
    {
        return Id == null ? 0 : Id.GetHashCode();
    }

    public bool Equals(Device other)
    {
        return other.Id == Id;
    }
}
