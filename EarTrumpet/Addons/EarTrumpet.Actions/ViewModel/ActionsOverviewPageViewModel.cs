using EarTrumpet.Actions.DataModel;
using EarTrumpet.Actions.DataModel.Serialization;
using EarTrumpet.UI.Helpers;
using EarTrumpet.UI.ViewModels;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;

namespace EarTrumpet.Actions.ViewModel;

// Settings > Actions: New action, the saved actions (each opens its own page) and import and export.
public class ActionsOverviewPageViewModel : SettingsPageViewModel
{
    public ObservableCollection<ActionListItemViewModel> Items { get; } = [];
    public bool HasActions => Items.Count > 0;
    public ICommand New { get; }
    public ICommand Import { get; }
    public ICommand Export { get; }

    private readonly ActionsCategoryViewModel _parent;

    public ActionsOverviewPageViewModel(ActionsCategoryViewModel parent) : base(null)
    {
        _parent = parent;
        Title = Properties.Resources.MyActionsText;
        Glyph = "\xE945";
        Keywords = $"{Properties.Resources.AddonDescriptionText} {Properties.Resources.ImportAndExportTitle}";

        New = new RelayCommand(parent.CreateNew);
        Import = new RelayCommand(parent.Import);
        Export = new RelayCommand(parent.Export);

        // Shown again after an action was edited or deleted: read the list anew.
        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(IsSelected) && IsSelected)
            {
                Refresh();
            }
        };
        Refresh();
    }

    public void Refresh()
    {
        Items.Clear();
        foreach (var action in EarTrumpetActionsAddon.Current.GetActionsCopy())
        {
            var id = action.Id;
            Items.Add(new ActionListItemViewModel(action, () => _parent.Open(id)));
        }
        RaisePropertyChanged(nameof(HasActions));
    }
}

// An action in the list: its name and what it does, in one line.
public class ActionListItemViewModel
{
    public string DisplayName { get; }
    public string Summary { get; }
    public ICommand Open { get; }

    public ActionListItemViewModel(EarTrumpetAction action, Action open)
    {
        DisplayName = string.IsNullOrWhiteSpace(action.DisplayName) ? Properties.Resources.NewActionText : action.DisplayName;
        Summary = Summarize(action);
        Open = new RelayCommand(open);
    }

    // "Ctrl+Alt+1 is typed → Make Headphones the default device"
    private static string Summarize(EarTrumpetAction action)
    {
        var when = Describe(action.Triggers, $" {Properties.Resources.TriggerAdditionalText} ");
        var what = Describe(action.Actions, ", ");

        if (when.Length == 0 && what.Length == 0)
        {
            return Properties.Resources.ActionSummaryEmptyText;
        }
        if (when.Length == 0 || what.Length == 0)
        {
            return when + what;
        }
        return $"{when} → {what}";
    }

    private static string Describe(IEnumerable<Part> parts, string separator) =>
        string.Join(separator, parts.Select(Describe).Where(text => !string.IsNullOrWhiteSpace(text)));

    private static string Describe(Part part)
    {
        try
        {
            return PartViewModelFactory.Create(part).ToPlainText();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.WriteLine($"ActionListItemViewModel Describe: {part.GetType().Name}: {ex.Message}");
            return null;
        }
    }
}
