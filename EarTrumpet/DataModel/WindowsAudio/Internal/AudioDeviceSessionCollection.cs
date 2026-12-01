using EarTrumpet.DataModel.Audio;
using EarTrumpet.Extensions;
using EarTrumpet.Interop;
using EarTrumpet.Interop.MMDeviceAPI;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Threading;
using Windows.Win32;
using Windows.Win32.Media.Audio;

namespace EarTrumpet.DataModel.WindowsAudio.Internal;

internal class AudioDeviceSessionCollection : IAudioSessionNotification
{
    public ObservableCollection<IAudioDeviceSession> Sessions => _sessions;

    private readonly Dispatcher _dispatcher;
    private readonly ObservableCollection<IAudioDeviceSession> _sessions = [];
    private readonly List<IAudioDeviceSession> _movedSessions = [];
    // Every session object we created (visible, moved or already expired), so Release() can detach them all.
    private readonly List<AudioDeviceSession> _createdSessions = [];
    private IAudioSessionManager2 _sessionManager;
    private WeakReference<IAudioDevice> _parent;
    private volatile bool _isReleased;

    public AudioDeviceSessionCollection(IAudioDevice parent, IMMDevice device, Dispatcher foregroundDispatcher)
    {
        _parent = new WeakReference<IAudioDevice>(parent);
        _dispatcher = foregroundDispatcher;

        try
        {
            _sessionManager = device.Activate<IAudioSessionManager2>();
            _sessionManager.RegisterSessionNotification(this);
            
            var enumerator = _sessionManager.GetSessionEnumerator();
            enumerator.GetCount(out var count);

            for (var i = 0; i < count; i++)
            {
                enumerator.GetSession(i, out var session);
                CreateAndAddSession(session);
            }
        }
        catch (Exception ex)
        {
            device.GetId(out var deviceId);
            Trace.WriteLine($"AudioDeviceSessionCollection Create dev={deviceId} {ex}");

            // We caught the device mid-reset (e.g. an equalizer restarting its virtual device). Without a working
            // session manager this device would show no apps at all, so try again shortly (bounded).
            if (ex.Is(HRESULT.AUDCLNT_E_DEVICE_INVALIDATED))
            {
                RequestManagerRefresh("session manager invalidated during creation", isRetry: true);
            }
        }
    }

    ~AudioDeviceSessionCollection()
    {
        foreach (var session in _sessions)
        {
            session.PropertyChanged -= Session_PropertyChanged;
        }

        foreach (var session in _movedSessions)
        {
            session.PropertyChanged -= MovedSession_PropertyChanged;
        }

        if (!_isReleased)
        {
            _sessionManager?.UnregisterSessionNotification(this);
        }
    }

    /// <summary>
    ///     Stop receiving session notifications and detach every session we created.
    ///     Called when the owning device is dropped by the device manager. Must not be called from the UI thread.
    /// </summary>
    internal void Release()
    {
        if (_isReleased)
        {
            return;
        }
        _isReleased = true;

        try
        {
            _sessionManager?.UnregisterSessionNotification(this);
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"AudioDeviceSessionCollection Release UnregisterSessionNotification failed {ex}");
        }

        AudioDeviceSession[] sessions;
        lock (_createdSessions)
        {
            sessions = [.. _createdSessions];
            _createdSessions.Clear();
        }

        foreach (var session in sessions)
        {
            session.Release();
        }
    }

    private void CreateAndAddSession(IAudioSessionControl session)
    {
        if (_isReleased)
        {
            return;
        }

        try
        {
            if (!_parent.TryGetTarget(out var parent))
            {
                throw new Exception("Device session parent is invalid but device is still notifying.");
            }

            var newSession = new AudioDeviceSession(parent, session, _dispatcher);
            lock (_createdSessions)
            {
                _createdSessions.Add(newSession);
            }

            _dispatcher.BeginInvoke((Action)(() =>
            {
                if (_isReleased)
                {
                    return;
                }

                if (newSession.State == SessionState.Moved)
                {
                    _movedSessions.Add(newSession);
                    newSession.PropertyChanged += MovedSession_PropertyChanged;
                }
                else if (newSession.State != SessionState.Expired)
                {
                    AddSession(newSession);
                }
                else
                {
                    ForgetSession(newSession);
                }
            }));
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"AudioDeviceSessionCollection CreateAndAddSession {ex}");

            // A new session arrived but the device is already invalid: our view of this device is stale.
            if (ex.Is(HRESULT.AUDCLNT_E_DEVICE_INVALIDATED))
            {
                RequestManagerRefresh("new session on invalidated device", isRetry: false);
            }
        }
    }

    private void RequestManagerRefresh(string reason, bool isRetry)
    {
        if (!_isReleased && _parent.TryGetTarget(out var parent) && parent.Parent is AudioDeviceManager manager)
        {
            manager.RequestRefresh(reason, isRetry);
        }
    }

    void IAudioSessionNotification.OnSessionCreated(IAudioSessionControl NewSession)
    {
        Trace.WriteLine($"AudioDeviceSessionCollection OnSessionCreated");
        CreateAndAddSession(NewSession);
    }

    private void AddSession(IAudioDeviceSession session)
    {
        Trace.WriteLine($"AudioDeviceSessionCollection AddSession {session.ExeName} {session.Id}");

        session.PropertyChanged += Session_PropertyChanged;

        if (_parent.TryGetTarget(out var parent))
        {
            foreach (AudioDeviceSessionGroup appGroup in _sessions)
            {
                if (appGroup.AppId == session.AppId)
                {
                    foreach (AudioDeviceSessionGroup appSessionGroup in appGroup.Sessions)
                    {
                        if (appSessionGroup.GroupingParam == ((IAudioDeviceSessionInternal)session).GroupingParam)
                        {
                            // If there is a session in the same process, inherit safely.
                            // (Avoids a minesweeper ad playing at max volume when app should be muted)
                            session.IsMuted = session.IsMuted || appSessionGroup.IsMuted;
                            appSessionGroup.AddSession(session);
                            return;
                        }
                    }

                    session.IsMuted = session.IsMuted || appGroup.IsMuted;
                    appGroup.AddSession(new AudioDeviceSessionGroup(parent, session));
                    return;
                }
            }

            _sessions.Add(new AudioDeviceSessionGroup(parent, new AudioDeviceSessionGroup(parent, session)));
        }
    }

    internal void UnHideSessionsForProcessId(uint processId)
    {
        foreach (var session in _movedSessions.ToArray())  // Use snapshot since enumeration will be modified.
        {
            if (session.ProcessId == processId)
            {
                _movedSessions.Remove(session);
                session.PropertyChanged -= MovedSession_PropertyChanged;

                ((IAudioDeviceSessionInternal)session).UnHide();

                AddSession(session);
            }
        }
    }

    public void MoveHiddenAppsToDevice(string appId, string id)
    {
        foreach (var session in _movedSessions)
        {
            if (session.AppId == appId)
            {
                ((IAudioDeviceSessionInternal)session).MoveToDevice(id, false);
            }
        }
    }

    private void RemoveSession(IAudioDeviceSession session)
    {
        Trace.WriteLine($"AudioDeviceSessionCollection RemoveSession {session.ExeName} {session.Id}");

        session.PropertyChanged -= Session_PropertyChanged;

        foreach (AudioDeviceSessionGroup appGroup in _sessions)
        {
            foreach (AudioDeviceSessionGroup appSessionGroup in appGroup.Sessions)
            {
                if (appSessionGroup.Sessions.Contains(session))
                {
                    appSessionGroup.RemoveSession(session);

                    // Delete the now-empty app session group.
                    if (!appSessionGroup.Sessions.Any())
                    {
                        appGroup.RemoveSession(appSessionGroup);
                        break;
                    }
                }
            }

            // Delete the now-empty app.
            if (!appGroup.Sessions.Any())
            {
                _sessions.Remove(appGroup);
                break;
            }
        }
    }

    // An expired session is never shown again, so stop listening to it and let it be collected.
    private void ForgetSession(IAudioDeviceSession session)
    {
        if (session is not AudioDeviceSession audioSession)
        {
            return;
        }

        lock (_createdSessions)
        {
            _createdSessions.Remove(audioSession);
        }

        Task.Run(audioSession.Release);
    }

    private void Session_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        var session = (IAudioDeviceSession)sender;

        if (e.PropertyName == nameof(session.State))
        {
            if (session.State == SessionState.Expired)
            {
                RemoveSession(session);
                ForgetSession(session);
            }
            else if (session.State == SessionState.Moved)
            {
                RemoveSession(session);
                _movedSessions.Add(session);
                session.PropertyChanged += MovedSession_PropertyChanged;
            }
        }
    }

    private void MovedSession_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        var session = (IAudioDeviceSession)sender;

        if (e.PropertyName == nameof(session.State) && session.State == SessionState.Active)
        {
            _movedSessions.Remove(session);
            session.PropertyChanged -= MovedSession_PropertyChanged;

            AddSession(session);
        }
    }
}
