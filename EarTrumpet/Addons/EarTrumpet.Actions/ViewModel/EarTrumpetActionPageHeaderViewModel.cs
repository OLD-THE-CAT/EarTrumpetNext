using EarTrumpet.UI.ViewModels;
using System.ComponentModel;
using System.Windows.Input;

namespace EarTrumpet.Actions.ViewModel;

// The title of an action's page: "Actions > the action's name", the first part leading back to the list (breadcrumb,
// as in Windows 11 Settings).
public class EarTrumpetActionPageHeaderViewModel : SettingsPageHeaderViewModel
{
    public string ParentTitle => Properties.Resources.MyActionsText;
    public string DisplayName => _parent.Title;
    public ICommand GoBack => _parent.GoBack;

    private readonly EarTrumpetActionViewModel _parent;

    public EarTrumpetActionPageHeaderViewModel(EarTrumpetActionViewModel parent) : base(parent)
    {
        _parent = parent;
        ((INotifyPropertyChanged)_parent).PropertyChanged += OnParentPropertyChanged;
    }

    private void OnParentPropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsPageViewModel.Title))
        {
            RaisePropertyChanged(nameof(DisplayName));
        }
    }
}
