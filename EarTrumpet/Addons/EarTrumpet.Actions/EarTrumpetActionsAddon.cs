using EarTrumpet.Actions.DataModel;
using EarTrumpet.Actions.DataModel.Processing;
using EarTrumpet.Actions.DataModel.Serialization;
using EarTrumpet.Actions.ViewModel;
using EarTrumpet.DataModel.Storage;
using EarTrumpet.Extensibility;
using EarTrumpet.UI.Helpers;
using EarTrumpet.UI.ViewModels;
using System;
using System.Collections.Generic;
using System.Composition;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace EarTrumpet.Actions;

// Actions: "when ... (only if ...) do ...", e.g. a hotkey that makes a device the default one. EarTrumpet Next loads it in
// every build (the original only in developer builds, see App.xaml.cs); its page is Settings > Actions.
[Export(typeof(EarTrumpetAddon))]
public class EarTrumpetActionsAddon : EarTrumpetAddon, IEarTrumpetAddonEvents, IEarTrumpetAddonSettingsPage, IEarTrumpetAddonNotificationAreaContextMenu
{
    public static EarTrumpetActionsAddon Current { get; private set; }
    public LocalVariablesContainer LocalVariables { get; private set; }

    public EarTrumpetActionsAddon() : base()
    {
        DisplayName = Properties.Resources.MyActionsText;
    }

    // The actions in effect: the ones the triggers are registered for. Setting saves them and registers them again.
    public EarTrumpetAction[] Actions
    {
        get => _actions;
        set
        {
            Settings.Set(c_actionsSettingKey, value);
            LoadAndRegister();
        }
    }

    private readonly string c_actionsSettingKey = "ActionsData";
    private EarTrumpetAction[] _actions = Array.Empty<EarTrumpetAction>();
    private TriggerManager _triggerManager = new();

    public void OnAddonEvent(AddonEventKind evt)
    {
        if (evt == AddonEventKind.AddonsInitialized)
        {
            Current = this;
            LocalVariables = new LocalVariablesContainer(Settings);

            _triggerManager.Triggered += OnTriggered;
            LoadAndRegister();

            _triggerManager.OnEvent(AddonEventKind.InitializeAddon);
        }
        else if (evt == AddonEventKind.AppShuttingDown)
        {
            _triggerManager.OnEvent(AddonEventKind.AppShuttingDown);
        }
    }

    public SettingsCategoryViewModel GetSettingsCategory()
    {
        LoadAddonResources();
        return new ActionsCategoryViewModel();
    }

    // Actions started from the tray icon menu ("I use this action's item in the tray icon menu").
    public IEnumerable<ContextMenuItem> NotificationAreaContextMenuItems
    {
        get
        {
            var ret = new List<ContextMenuItem>();

            if (EarTrumpetActionsAddon.Current == null)
            {
                return ret;
            }

            var icon = Application.Current?.TryFindResource("FluentIcon.Flash_20") as Geometry;
            foreach (var item in EarTrumpetActionsAddon.Current.Actions.Where(a => a.Triggers.FirstOrDefault(ax => ax is ContextMenuTrigger) != null))
            {
                ret.Add(new ContextMenuItem
                {
                    // An icon like the other items of the menu; it used to be a check mark on every item.
                    Icon = icon,
                    DisplayName = item.DisplayName,
                    Command = new RelayCommand(() => TriggerAction(item))
                });
            }
            return ret;
        }
    }

    private void LoadAndRegister()
    {
        _triggerManager.Clear();
        _actions = Settings.Get(c_actionsSettingKey, Array.Empty<EarTrumpetAction>());
        _actions.SelectMany(a => a.Triggers).ToList().ForEach(t => _triggerManager.Register(t));
    }

    // Copies of the saved actions to edit: changes reach the actions in effect only through Actions.
    public EarTrumpetAction[] GetActionsCopy()
    {
        var data = Settings.Get(c_actionsSettingKey, "");
        return string.IsNullOrWhiteSpace(data) ? [] : Serializer.FromString<EarTrumpetAction[]>(data);
    }

    // Adds the actions of an exported file. An action that is here already (the same id) is replaced by the file's
    // copy, so importing a backup brings back deleted actions without doubling the others: they used to be added
    // again under new ids, and their hotkeys clashed (original EarTrumpet issue #1775). Returns how many were read.
    public int Import(string fileName)
    {
        var imported = Serializer.FromString<EarTrumpetAction[]>(File.ReadAllText(fileName));
        var actions = GetActionsCopy().ToList();
        foreach (var action in imported)
        {
            var index = actions.FindIndex(a => a.Id == action.Id);
            if (index >= 0)
            {
                actions[index] = action;
            }
            else
            {
                actions.Add(action);
            }
        }
        Actions = [.. actions];
        return imported.Length;
    }

    public string Export()
    {
        return Settings.Get(c_actionsSettingKey, "");
    }

    // Actions that react to device and app events can set each other off without end, e.g. "when A becomes the default
    // device, make B the default" and the reverse; EarTrumpet then crashed (original EarTrumpet issue #1720). An action
    // set off by such an event more than LoopLimit times within LoopWindow is skipped until it calms down. Hotkeys are
    // not limited: a held hotkey repeats quickly on purpose (volume up, volume down).
    private const int LoopLimit = 10;
    private static readonly TimeSpan LoopWindow = TimeSpan.FromSeconds(3);
    private readonly Dictionary<Guid, Queue<DateTime>> _recentEventRuns = [];

    private void OnTriggered(BaseTrigger trigger)
    {
        var action = Actions.FirstOrDefault(a => a.Triggers.Contains(trigger));
        if (action == null)
        {
            return;
        }

        if ((trigger is DeviceEventTrigger || trigger is AppEventTrigger) && IsLooping(action))
        {
            Trace.WriteLine($"EarTrumpetActionsAddon OnTriggered: '{action.DisplayName}' skipped, set off {LoopLimit} times in {LoopWindow.TotalSeconds} s");
            return;
        }

        try
        {
            if (action.Conditions.All(c => ConditionProcessor.IsMet(c)))
            {
                TriggerAction(action);
            }
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"EarTrumpetActionsAddon OnTriggered: '{action.DisplayName}' conditions failed: {ex}");
        }
    }

    private bool IsLooping(EarTrumpetAction action)
    {
        var now = DateTime.UtcNow;
        if (!_recentEventRuns.TryGetValue(action.Id, out var runs))
        {
            runs = _recentEventRuns[action.Id] = new Queue<DateTime>();
        }

        while (runs.Count > 0 && now - runs.Peek() > LoopWindow)
        {
            runs.Dequeue();
        }

        if (runs.Count >= LoopLimit)
        {
            return true;
        }

        runs.Enqueue(now);
        return false;
    }

    // Each part on its own: one that fails (a device that has just gone away) no longer stops the rest or crashes EarTrumpet.
    public static void TriggerAction(EarTrumpetAction action)
    {
        Trace.WriteLine($"EarTrumpetActionsAddon TriggerAction: '{action.DisplayName}'");
        foreach (var part in action.Actions.ToList())
        {
            try
            {
                ActionProcessor.Invoke(part);
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"EarTrumpetActionsAddon TriggerAction: {part.GetType().Name} failed: {ex}");
            }
        }
    }
}
