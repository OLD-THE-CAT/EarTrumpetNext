using EarTrumpet.Actions.DataModel.Serialization;
using EarTrumpet.UI.ViewModels;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace EarTrumpet.Actions.ViewModel;

// Settings > Actions. One page in the navigation pane, the list of actions (ActionsOverviewPageViewModel); an action
// opens on a page of its own (EarTrumpetActionViewModel), saved as it is edited, as in Windows 11 Settings. The original
// listed every action in the navigation pane, with Save and Edit buttons and a separate import and export page.
public class ActionsCategoryViewModel : SettingsCategoryViewModel
{
    public ActionsOverviewPageViewModel Overview { get; }

    public ActionsCategoryViewModel()
        : base(Properties.Resources.MyActionsText, "\xE945", Properties.Resources.AddonDescriptionText, EarTrumpetActionsAddon.Current.Manifest.Id, new ObservableCollection<SettingsPageViewModel>())
    {
        IsBuiltIn = true;
        Overview = new ActionsOverviewPageViewModel(this);
        Pages.Add(Overview);

        // Nothing is made up on opening: an empty, unsaved "New action" used to appear each time (original EarTrumpet
        // issues #834, #1647). A new action is saved once something in it is changed.
    }

    public void CreateNew()
    {
        var names = EarTrumpetActionsAddon.Current.GetActionsCopy().Select(a => a.DisplayName).ToHashSet();
        var name = Properties.Resources.NewActionText;
        for (var i = 2; names.Contains(name); i++)
        {
            name = $"{Properties.Resources.NewActionText} {i}";
        }

        Selected = new EarTrumpetActionViewModel(this, new EarTrumpetAction { DisplayName = name }, isNew: true);
    }

    public void Open(Guid id)
    {
        var action = EarTrumpetActionsAddon.Current.GetActionsCopy().FirstOrDefault(a => a.Id == id);
        if (action != null)
        {
            Selected = new EarTrumpetActionViewModel(this, action, isNew: false);
        }
    }

    // Back to the list; the action's page saves itself on the way out (NavigatingFrom).
    public void ShowOverview()
    {
        Selected = Overview;
    }

    // In place: the list keeps its order (a saved action used to jump to the top).
    public void Save(EarTrumpetActionViewModel editor)
    {
        var action = editor.GetAction();
        var actions = EarTrumpetActionsAddon.Current.GetActionsCopy().ToList();
        var index = actions.FindIndex(a => a.Id == action.Id);
        if (index >= 0)
        {
            actions[index] = action;
        }
        else
        {
            actions.Add(action);
        }

        EarTrumpetActionsAddon.Current.Actions = [.. actions];
        Trace.WriteLine($"ActionsCategoryViewModel Save: '{action.DisplayName}', {actions.Count} actions");
    }

    public void Delete(EarTrumpetActionViewModel editor)
    {
        if (editor.IsNew)
        {
            // Never saved: nothing to delete.
            editor.Discard();
            ShowOverview();
            return;
        }

        ShowDialog(Properties.Resources.DeleteActionDialogTitle, Properties.Resources.DeleteActionDialogText,
            Properties.Resources.DeleteActionDialogYesText, () =>
            {
                editor.Discard();
                EarTrumpetActionsAddon.Current.Actions = [.. EarTrumpetActionsAddon.Current.GetActionsCopy().Where(a => a.Id != editor.Id)];
                Trace.WriteLine($"ActionsCategoryViewModel Delete: '{editor.DisplayName}'");
                ShowOverview();
            },
            Properties.Resources.DeleteActionDialogNoText, () => { });
    }

    // Automated tests: EARTRUMPET_ACTIONS_FILE=<path> makes Import and Export use that file without the file dialog,
    // which would show the user's own folders (like EARTRUMPET_DEMO, nothing a user sets).
    private static string TestFile => Environment.GetEnvironmentVariable("EARTRUMPET_ACTIONS_FILE");

    public void Import()
    {
        var fileName = TestFile;
        if (string.IsNullOrEmpty(fileName))
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                DefaultExt = ".eta-xml",
                Filter = $"{Properties.Resources.EtaXmlFileText}|*.eta-xml"
            };
            if (dlg.ShowDialog() != true)
            {
                return;
            }
            fileName = dlg.FileName;
        }

        try
        {
            var count = EarTrumpetActionsAddon.Current.Import(fileName);
            Trace.WriteLine($"ActionsCategoryViewModel Import: {count} actions");
            Overview.Refresh();
        }
        catch (Exception ex)
        {
            // It used to fail without a word.
            Trace.WriteLine($"ActionsCategoryViewModel Import failed: {ex}");
            ShowDialog(Properties.Resources.ImportFailedTitle, Properties.Resources.ImportFailedText,
                Properties.Resources.ImportFailedButtonText, () => { }, null, null);
        }
    }

    public void Export()
    {
        var fileName = TestFile;
        if (string.IsNullOrEmpty(fileName))
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                FileName = Properties.Resources.MyActionsText,
                DefaultExt = ".eta-xml",
                Filter = $"{Properties.Resources.EtaXmlFileText}|*.eta-xml"
            };
            if (dlg.ShowDialog() != true)
            {
                return;
            }
            fileName = dlg.FileName;
        }

        try
        {
            File.WriteAllText(fileName, EarTrumpetActionsAddon.Current.Export(), Encoding.Unicode);
            Trace.WriteLine("ActionsCategoryViewModel Export: done");
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"ActionsCategoryViewModel Export failed: {ex}");
        }
    }
}
