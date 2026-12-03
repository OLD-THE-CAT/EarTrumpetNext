using EarTrumpet.Extensibility;
using EarTrumpet.Interop.Helpers;
using EarTrumpet.Actions.DataModel.Enum;
using EarTrumpet.Actions.DataModel.Serialization;
using System;
using System.Collections.Generic;

namespace EarTrumpet.Actions.DataModel.Processing;

internal class TriggerManager
{
    public event Action<BaseTrigger> Triggered;

    private List<EventTrigger> _eventTriggers = [];
    private readonly List<HotkeyTrigger> _hotkeyTriggers = [];
    private AudioTriggerManager _audioManager;

    public TriggerManager()
    {
        _audioManager = new AudioTriggerManager();
        _audioManager.Triggered += (t) => Triggered?.Invoke(t);
        HotkeyManager.Current.KeyPressed += OnHotkeyPressed;
    }

    // Called before the triggers are registered again (each time the actions are saved). The hotkeys are released too:
    // a hotkey of a deleted or changed action used to stay taken (no other program got it) until EarTrumpet restarted,
    // and every save added one more KeyPressed handler.
    public void Clear()
    {
        ProcessWatcher.Current.Clear();
        _eventTriggers.Clear();
        _audioManager.Clear();

        foreach (var trigger in _hotkeyTriggers)
        {
            HotkeyManager.Current.Unregister(trigger.Option);
        }
        _hotkeyTriggers.Clear();
    }

    private void OnHotkeyPressed(HotkeyData data)
    {
        foreach (var trigger in _hotkeyTriggers.ToArray())
        {
            if (data.Equals(trigger.Option))
            {
                Triggered?.Invoke(trigger);
            }
        }
    }

    public void OnEvent(AddonEventKind evt)
    {
        foreach (var trigger in _eventTriggers)
        {
            if ((trigger.Option == EarTrumpetEventKind.Startup && evt == AddonEventKind.InitializeAddon) ||
                (trigger.Option == EarTrumpetEventKind.Shutdown && evt == AddonEventKind.AppShuttingDown))
            {
                Triggered?.Invoke(trigger);
            }
        }
    }

    public void Register(BaseTrigger trig)
    {
        if (trig is ProcessTrigger)
        {
            var trigger = (ProcessTrigger)trig;
            if (!string.IsNullOrWhiteSpace(trigger.Text))
            {
                if (trigger.Option == ProcessEventKind.Start)
                {
                    ProcessWatcher.Current.RegisterStart(trigger.Text, () => Triggered?.Invoke(trig));
                }
                else
                {
                    ProcessWatcher.Current.RegisterStop(trigger.Text, () => Triggered?.Invoke(trig));
                }
            }
        }
        else if (trig is EventTrigger)
        {
            _eventTriggers.Add((EventTrigger)trig);
        }
        else if (trig is DeviceEventTrigger)
        {
            _audioManager.Register(trig);
        }
        else if (trig is AppEventTrigger)
        {
            _audioManager.Register(trig);
        }
        else if (trig is HotkeyTrigger)
        {
            var trigger = (HotkeyTrigger)trig;
            if (trigger.Option != null && !trigger.Option.IsEmpty)
            {
                HotkeyManager.Current.Register(trigger.Option);
                _hotkeyTriggers.Add(trigger);
            }
        }
        else if (trig is ContextMenuTrigger)
        {
            // Nothing to do.
        }
        else
        {
            throw new NotImplementedException();
        }
    }
}
