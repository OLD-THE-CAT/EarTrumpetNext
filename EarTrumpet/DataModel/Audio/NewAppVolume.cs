using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Linq;

namespace EarTrumpet.DataModel.Audio;

/// <summary>
///     Settings > Community settings > Volume of new apps: an app EarTrumpet sees for the first time starts at the volume
///     set there instead of the 100% Windows gives an app it doesn't know (a frequent request in the original EarTrumpet).
///     Windows itself remembers the volume of every app it has played, so only apps new to EarTrumpet are touched: the
///     apps it has seen are kept (AppSettings.KnownApps), whether the setting is on or not, and an app the user has set
///     keeps its volume: only an app at 100% and not muted (as Windows starts one it has never played) is changed, so
///     the setting never unmutes an app or undoes a volume set before. Whatever shows up in the first seconds after
///     EarTrumpet starts counts as seen and is left alone: Windows reports the apps already running one by one, not all
///     at once. Playback only; system sounds are not apps.
/// </summary>
internal sealed class NewAppVolume
{
    private static readonly TimeSpan StartupGrace = TimeSpan.FromSeconds(10);

    private readonly IAudioDeviceManager _manager;
    private readonly AppSettings _settings;
    private readonly HashSet<string> _known;
    private readonly DateTime _startedAt = DateTime.UtcNow;

    public NewAppVolume(IAudioDeviceManager manager, AppSettings settings)
    {
        _manager = manager;
        _settings = settings;
        _known = new HashSet<string>(settings.KnownApps, StringComparer.OrdinalIgnoreCase);

        _manager.Devices.CollectionChanged += OnDevicesChanged;
        ListenToAll();
    }

    private void ListenToAll()
    {
        foreach (var device in _manager.Devices.ToArray())
        {
            Listen(device);
        }
    }

    private void OnDevicesChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                foreach (IAudioDevice device in e.NewItems)
                {
                    Listen(device);
                }
                break;
            case NotifyCollectionChangedAction.Remove:
                foreach (IAudioDevice device in e.OldItems)
                {
                    device.Groups.CollectionChanged -= OnAppsChanged;
                }
                break;
            case NotifyCollectionChangedAction.Reset:
                ListenToAll();
                break;
        }
    }

    private void Listen(IAudioDevice device)
    {
        device.Groups.CollectionChanged -= OnAppsChanged;
        device.Groups.CollectionChanged += OnAppsChanged;
        foreach (var app in device.Groups.ToArray())
        {
            OnAppAppeared(app);
        }
    }

    private void OnAppsChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add)
        {
            foreach (IAudioDeviceSession app in e.NewItems)
            {
                OnAppAppeared(app);
            }
        }
    }

    private void OnAppAppeared(IAudioDeviceSession app)
    {
        if (app.IsSystemSoundsSession || string.IsNullOrEmpty(app.AppId) || !_known.Add(app.AppId))
        {
            return;
        }

        _settings.KnownApps = [.. _known];

        if (DateTime.UtcNow - _startedAt < StartupGrace)
        {
            Trace.WriteLine($"NewAppVolume: {app.AppId} seen while starting, left as it is");
        }
        else if (_settings.NewAppVolumeEnabled && (app.IsMuted || app.GetVolumeScalar() < 0.995f))
        {
            // Windows starts an app it has never played at 100% and not muted. Any other volume, or mute, is one Windows
            // remembers for it (set before EarTrumpet kept its list, after an update, or while it wasn't running).
            Trace.WriteLine($"NewAppVolume: {app.AppId} is new to EarTrumpet but has its own volume, left as it is");
        }
        else if (_settings.NewAppVolumeEnabled)
        {
            SetVolume(app, _settings.NewAppVolumeLevel);
        }
        else
        {
            Trace.WriteLine($"NewAppVolume: {app.AppId} is new (the setting is off)");
        }
    }

    // The level is a position on the volume slider, like the volume step: percent, or the same share of the dB scale.
    private void SetVolume(IAudioDeviceSession app, int percent)
    {
        try
        {
            if (App.Settings.UseLogarithmicVolume)
            {
                app.SetVolumeLogarithmic(App.Settings.LogarithmicVolumeMinDb * (1 - percent / 100f));
            }
            else
            {
                app.SetVolumeScalar(percent / 100f);
            }
            Trace.WriteLine($"NewAppVolume: {app.AppId} is new, volume set to {percent}%");
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"NewAppVolume: {app.AppId}: {ex.Message}");
        }
    }
}
