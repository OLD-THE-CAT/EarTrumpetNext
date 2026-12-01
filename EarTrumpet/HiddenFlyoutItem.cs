namespace EarTrumpet;

public enum HiddenFlyoutItemKind
{
    PlaybackDevice,
    RecordingDevice,
    App,
}

/// <summary>
///     A device or app hidden from the volume flyout (it stays in the mixer). Stored in the settings as XML,
///     with the name it had when it was hidden, so Settings > Hidden items can list it while it is gone.
/// </summary>
public class HiddenFlyoutItem
{
    public HiddenFlyoutItemKind Kind { get; set; }

    // The endpoint ID of a device, or the AppId of an app (its executable path, or the AUMID of a Store app),
    // so an app stays hidden on every device and after it restarts.
    public string Id { get; set; }

    public string DisplayName { get; set; }
}
