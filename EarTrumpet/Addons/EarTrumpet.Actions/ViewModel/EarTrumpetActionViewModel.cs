using EarTrumpet.UI.Helpers;
using EarTrumpet.UI.ViewModels;
using EarTrumpet.Actions.DataModel;
using EarTrumpet.Actions.DataModel.Serialization;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using System.Windows.Threading;

namespace EarTrumpet.Actions.ViewModel;

// The page of one action (Settings > Actions > the action): its name, "When", "Only if" and "Do". Saved as it is edited,
// half a second after the last change and when the page is left, as in Windows 11 Settings; the original had Save and
// Edit buttons and asked about unsaved changes on leaving.
public class EarTrumpetActionViewModel : SettingsPageViewModel
{
    public ICommand Delete { get; }
    public ICommand GoBack { get; }
    public Guid Id => _action.Id;

    // Not saved yet (a new action nobody changed): leaving it adds nothing to the list.
    public bool IsNew { get; private set; }

    public string DisplayName
    {
        get => _action.DisplayName;
        set
        {
            if (DisplayName != value)
            {
                _action.DisplayName = value;
                RaisePropertyChanged(nameof(DisplayName));
                Title = ShownName;
                ScheduleSave();
            }
        }
    }

    private string ShownName => string.IsNullOrWhiteSpace(DisplayName) ? Properties.Resources.NewActionText : DisplayName;

    public List<ContextMenuItem> NewTriggers => [.. PartViewModelFactory.Create<BaseTrigger>().Select(t => MakeItem(t)).OrderBy(t => t.DisplayName)];
    public List<ContextMenuItem> NewConditions => [.. PartViewModelFactory.Create<BaseCondition>().Select(t => MakeItem(t)).OrderBy(t => t.DisplayName)];
    public List<ContextMenuItem> NewActions => [.. PartViewModelFactory.Create<BaseAction>().Select(t => MakeItem(t)).OrderBy(t => t.DisplayName)];

    public ObservableCollection<PartViewModel> Triggers { get; }
    public ObservableCollection<PartViewModel> Conditions { get; }
    public ObservableCollection<PartViewModel> Actions { get; }

    private readonly EarTrumpetAction _action;
    private readonly ActionsCategoryViewModel _parent;
    private readonly DispatcherTimer _saveTimer;
    private bool _isDirty;
    private bool _isDiscarded;

    public EarTrumpetActionViewModel(ActionsCategoryViewModel parent, EarTrumpetAction action, bool isNew) : base(null)
    {
        _parent = parent;
        _action = action;
        IsNew = isNew;
        NavigationParent = parent.Overview;
        Glyph = "\xE945";
        Title = ShownName;

        Triggers = new ObservableCollection<PartViewModel>(action.Triggers.Select(t => CreatePartViewModel(t)));
        Conditions = new ObservableCollection<PartViewModel>(action.Conditions.Select(t => CreatePartViewModel(t)));
        Actions = new ObservableCollection<PartViewModel>(action.Actions.Select(t => CreatePartViewModel(t)));
        foreach (var list in new[] { Triggers, Conditions, Actions })
        {
            UpdateJoiningWords(list);
            list.CollectionChanged += Parts_CollectionChanged;
        }

        _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _saveTimer.Tick += (_, __) => SaveNow();

        Delete = new RelayCommand(() => _parent.Delete(this));
        GoBack = new RelayCommand(_parent.ShowOverview);
        Header = new EarTrumpetActionPageHeaderViewModel(this);
    }

    private void ScheduleSave()
    {
        if (_isDiscarded)
        {
            return;
        }

        _isDirty = true;
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    public void SaveNow()
    {
        _saveTimer.Stop();
        if (_isDirty && !_isDiscarded)
        {
            _isDirty = false;
            _parent.Save(this);
            IsNew = false;
        }
    }

    // Deleted: nothing of it is saved any more.
    public void Discard()
    {
        _isDiscarded = true;
        _isDirty = false;
        _saveTimer.Stop();
    }

    public override bool NavigatingFrom(NavigationCookie cookie)
    {
        SaveNow();
        return base.NavigatingFrom(cookie);
    }

    public EarTrumpetAction GetAction()
    {
        _action.Triggers = new ObservableCollection<BaseTrigger>(Triggers.Select(t => (BaseTrigger)t.Part));
        _action.Conditions = new ObservableCollection<BaseCondition>(Conditions.Select(t => (BaseCondition)t.Part));
        _action.Actions = new ObservableCollection<BaseAction>(Actions.Select(t => (BaseAction)t.Part));
        return _action;
    }

    private void Parts_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        UpdateJoiningWords((ObservableCollection<PartViewModel>)sender);
        ScheduleSave();
    }

    // "or" between the triggers, "and" between the conditions and the actions: shown above each part but the first.
    private static void UpdateJoiningWords(ObservableCollection<PartViewModel> parts)
    {
        for (var i = 0; i < parts.Count; i++)
        {
            parts[i].IsShowingAdditionalText = i != 0;
        }
    }

    private ContextMenuItem MakeItem(PartViewModel part)
    {
        return new ContextMenuItem
        {
            DisplayName = part.AddText,
            Command = new RelayCommand(() =>
            {
                InitializeViewModel(part);
                GetListFromPart(part).Add(part);
            }),
        };
    }

    private PartViewModel CreatePartViewModel(Part part)
    {
        var ret = PartViewModelFactory.Create(part);
        InitializeViewModel(ret);
        return ret;
    }

    private void InitializeViewModel(PartViewModel part)
    {
        part.PropertyChanged += (_, e) =>
        {
            // The joining word above a part is not a change of the action.
            if (e.PropertyName != nameof(PartViewModel.AdditionalText))
            {
                ScheduleSave();
            }
        };
        part.Remove = new RelayCommand(() => GetListFromPart(part).Remove(part));
    }

    private ObservableCollection<PartViewModel> GetListFromPart(PartViewModel part)
    {
        if (part.Part is BaseTrigger)
        {
            return Triggers;
        }
        else if (part.Part is BaseCondition)
        {
            return Conditions;
        }
        else if (part.Part is BaseAction)
        {
            return Actions;
        }
        else
        {
            throw new NotImplementedException();
        }
    }
}
