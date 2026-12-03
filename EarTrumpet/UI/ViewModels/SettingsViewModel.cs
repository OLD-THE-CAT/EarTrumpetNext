using EarTrumpet.Extensions;
using EarTrumpet.Interop.Helpers;
using EarTrumpet.UI.Helpers;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace EarTrumpet.UI.ViewModels;

internal class SettingsViewModel : BindableBase, ISettingsViewModel
{
    public string Title { get; private set; }
    public ObservableCollection<SettingsCategoryViewModel> Categories { get; private set; }

    // Every page of every category, in the order the left navigation pane lists them.
    public ObservableCollection<SettingsNavigationItemViewModel> NavigationItems { get; } = [];

    // Links at the bottom of the navigation pane to the matching Windows pages.
    public ICommand OpenWindowsSoundSettings { get; } = new RelayCommand(() => SettingsPageHelper.Open("sound"));
    public ICommand OpenWindowsVolumeMixer { get; } = new RelayCommand(() => SettingsPageHelper.Open("apps-volume"));

    // ms-settings:apps-volume is "Volume mixer" on Windows 11 and "App volume and device preferences" on Windows 10.
    public string WindowsVolumeMixerText => Environment.OSVersion.IsAtLeast(OSVersions.Windows11)
        ? Properties.Resources.SettingsWindowsMixerText
        : Properties.Resources.SettingsWindowsAppVolumeText;

    // The same links for "Find a setting".
    public IReadOnlyList<(string Title, string Glyph, ICommand Command)> WindowsLinks =>
    [
        (Properties.Resources.SettingsWindowsSoundText, "\xE767", OpenWindowsSoundSettings),
        (WindowsVolumeMixerText, "\xE9E9", OpenWindowsVolumeMixer),
    ];

    // A search result for a setting: after navigating to its page, the window scrolls to the setting with this title.
    public event Action<string> SettingRevealRequested;

    private SettingsDialogViewModel _dialog;
    public SettingsDialogViewModel Dialog
    {
        get => _dialog;
        set
        {
            if (_dialog != value)
            {
                _dialog = value;
                RaisePropertyChanged(nameof(Dialog));
            }
        }
    }

    public void OnInvoked(object sender, SettingsCategoryViewModel toSelect)
    {
        Selected = toSelect;
    }

    private SettingsCategoryViewModel _selected;
    public SettingsCategoryViewModel Selected
    {
        get => _selected;
        set
        {
            if (_selected != value)
            {
                if (value is AdvertisedCategorySettingsViewModel ad)
                {
                    ad.Activate();
                    RaisePropertyChanged(nameof(Selected));
                    return;
                }

                NavigateTo(value, value?.Selected ?? value?.Pages.FirstOrDefault());
            }
        }
    }

    // The page shown, or for a page that isn't listed (an action opened from Actions) the listed page it was opened from.
    public SettingsNavigationItemViewModel SelectedNavigationItem
    {
        get
        {
            var page = _selected?.Selected;
            if (page == null)
            {
                return null;
            }

            return NavigationItems.FirstOrDefault(item => item.Category == _selected && item.Page == page) ??
                NavigationItems.FirstOrDefault(item => item.Category == _selected && item.Page == page.NavigationParent);
        }
        set
        {
            // The same item again (it stays selected while an action is open): not a navigation.
            if (value != null && value != SelectedNavigationItem)
            {
                NavigateTo(value.Category, value.Page);
            }
        }
    }

    private WindowViewState _state;

    public SettingsViewModel(string title, IEnumerable<SettingsCategoryViewModel> categories)
    {
        Title = title;
        Categories = new ObservableCollection<SettingsCategoryViewModel>(categories);
        foreach (var category in Categories)
        {
            category.PropertyChanged += OnCategoryPropertyChanged;
            category.Pages.CollectionChanged += (_, __) => RebuildNavigationItems();
        }
        RebuildNavigationItems();

        // Open on the About page (app name, version, links); the other pages are one click away.
        var start = NavigationItems.FirstOrDefault(item => item.Page is EarTrumpetAboutPageViewModel) ?? NavigationItems.FirstOrDefault();
        if (start != null)
        {
            NavigateTo(start.Category, start.Page);
        }
    }

    private void OnCategoryPropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsCategoryViewModel.Selected))
        {
            RaisePropertyChanged(nameof(SelectedNavigationItem));
        }
    }

    private void RebuildNavigationItems()
    {
        var categoriesWithPages = Categories.Where(c => !c.IsAd && c.Pages.Count > 0).ToList();
        var builtIn = categoriesWithPages.Where(c => c.IsBuiltIn).ToList();
        var addons = categoriesWithPages.Where(c => !c.IsBuiltIn).ToList();
        // Without installed add-ons a group name would only repeat the window title, so EarTrumpet's pages are listed
        // flat; with them, EarTrumpet's pages (the built-in Actions too) are one group and each add-on another.
        var showCategoryTitles = addons.Count > 0;
        var builtInTitle = builtIn.FirstOrDefault()?.Title;

        NavigationItems.Clear();

        // EarTrumpet's own pages and Actions, with About last.
        var builtInPages = builtIn.SelectMany(category => category.Pages.Select(page => (category, page)))
            .OrderBy(item => item.page is EarTrumpetAboutPageViewModel ? 1 : 0);
        foreach (var (category, page) in builtInPages)
        {
            var groupTitle = showCategoryTitles ? builtInTitle : page.GroupName;
            NavigationItems.Add(new SettingsNavigationItemViewModel(category, page, groupTitle));
        }

        foreach (var category in addons)
        {
            foreach (var page in category.Pages)
            {
                var groupTitle = page.GroupName == null ? category.Title : $"{category.Title} · {page.GroupName}";
                NavigationItems.Add(new SettingsNavigationItemViewModel(category, page, groupTitle));
            }
        }

        RaisePropertyChanged(nameof(SelectedNavigationItem));
    }

    public void InvokeSearchResult(SettingsCategoryViewModel cat, SettingsPageViewModel page, string settingTitle = null)
    {
        NavigateTo(cat, page);

        if (settingTitle != null && _selected == cat && cat.Selected == page)
        {
            SettingRevealRequested?.Invoke(settingTitle);
        }
    }

    private void NavigateTo(SettingsCategoryViewModel category, SettingsPageViewModel page)
    {
        if (category == _selected && (category == null || category.Selected == page))
        {
            RaisePropertyChanged(nameof(SelectedNavigationItem));
            return;
        }

        void Commit() => CommitNavigation(category, page);

        // The current page may keep us (e.g. to confirm unsaved changes) and continue later through the cookie.
        if (_selected != null && !_selected.NavigatingFrom(new NavigationCookie(Commit)))
        {
            RaisePropertyChanged(nameof(Selected));
            RaisePropertyChanged(nameof(SelectedNavigationItem));
            return;
        }

        Commit();
    }

    private void CommitNavigation(SettingsCategoryViewModel category, SettingsPageViewModel page)
    {
        var categoryChanged = _selected != category;
        _selected = category;
        category?.SelectWithoutPrompt(page ?? category.Pages.FirstOrDefault());

        RaisePropertyChanged(nameof(Selected));
        RaisePropertyChanged(nameof(SelectedNavigationItem));

        if (categoryChanged && category != null)
        {
            category.NavigatedTo(this);
        }
    }

    public void OnClosing(object sender, CancelEventArgs e)
    {
        switch (_state)
        {
            case WindowViewState.Open:
                // Reject the close if the client page requests.
                if (Selected != null && !Selected.NavigatingFrom(new NavigationCookie(() => Window.GetWindow((DependencyObject)sender)?.Close())))
                {
                    return;
                }

                _state = WindowViewState.Closing;
                e.Cancel = true;
                WindowAnimationLibrary.BeginWindowExitAnimation((Window)sender, () =>
                {
                    _state = WindowViewState.CloseReady;
                    Window.GetWindow((DependencyObject)sender)?.Close();
                });
                break;
            case WindowViewState.Closing:
                // Ignore any requests while playing the close animation.
                e.Cancel = true;
                break;
            case WindowViewState.CloseReady:
                // Accept the close.
                break;
        }
    }

    public void ShowDialog(string title, string description, string btn1, string btn2, Action btn1Clicked, Action btn2Clicked)
    {
        Dialog = new SettingsDialogViewModel
        {
            Title = title,
            Description = description,
            Button1Text = btn1,
            Button2Text = btn2,
            Button1Command = new RelayCommand(() =>
            {
                Dialog = null;
                btn1Clicked?.Invoke();
            }),
            // btn2 null: a message with one button (the second is hidden).
            Button2Command = new RelayCommand(() =>
            {
                Dialog = null;
                btn2Clicked?.Invoke();
            })
        };
    }

    public void CompleteNavigation(NavigationCookie cookie)
    {
        cookie.Execute();
    }
}
