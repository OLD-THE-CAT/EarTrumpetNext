using EarTrumpet.UI.Helpers;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace EarTrumpet.UI.ViewModels;

/// <summary>
///     Settings > Hidden items: the devices and apps hidden from the volume flyout, each with a Show button.
///     Hiding happens in the flyout (right-click > Hide); this page is the only way back.
/// </summary>
public class EarTrumpetHiddenItemsPageViewModel : SettingsPageViewModel
{
    public class HiddenItemViewModel
    {
        public HiddenFlyoutItemKind Kind { get; init; }
        public string DisplayName { get; init; }
        public string KindText { get; init; }
        public ICommand Show { get; init; }
    }

    public ObservableCollection<HiddenItemViewModel> Items { get; } = [];
    public bool HasItems => Items.Count > 0;

    private readonly AppSettings _settings;

    public EarTrumpetHiddenItemsPageViewModel(AppSettings settings) : base(null)
    {
        _settings = settings;
        Title = Properties.Resources.SettingsHiddenItemsPageText;
        Glyph = "\xED1A";
        Keywords = $"{Properties.Resources.HideInFlyoutButtonText} {Properties.Resources.SettingsHiddenItemShowButton} {Properties.Resources.SettingsHiddenItemsDescription}";

        // Weak, so a closed settings window's page doesn't stay subscribed to the app-wide settings.
        WeakEventManager<AppSettings, EventArgs>.AddHandler(_settings, nameof(AppSettings.HiddenFlyoutItemsChanged), OnHiddenFlyoutItemsChanged);
        Reload();
    }

    private void OnHiddenFlyoutItemsChanged(object sender, EventArgs e) => Reload();

    private void Reload()
    {
        Items.Clear();
        foreach (var item in _settings.HiddenFlyoutItems.OrderBy(i => i.Kind).ThenBy(i => i.DisplayName, StringComparer.CurrentCultureIgnoreCase))
        {
            var id = item.Id;
            Items.Add(new HiddenItemViewModel
            {
                Kind = item.Kind,
                DisplayName = string.IsNullOrWhiteSpace(item.DisplayName) ? id : item.DisplayName,
                KindText = item.Kind switch
                {
                    HiddenFlyoutItemKind.PlaybackDevice => Properties.Resources.SettingsHiddenItemPlaybackDevice,
                    HiddenFlyoutItemKind.RecordingDevice => Properties.Resources.SettingsHiddenItemRecordingDevice,
                    _ => Properties.Resources.SettingsHiddenItemApp,
                },
                Show = new RelayCommand(() => _settings.ShowInFlyout(id)),
            });
        }

        // "Find a setting" finds every hidden device or app by its name.
        SearchTerms = Items.Select(i => new SettingsSearchTerm(i.DisplayName, i.KindText)).ToList();
        RaisePropertyChanged(nameof(HasItems));
    }
}
