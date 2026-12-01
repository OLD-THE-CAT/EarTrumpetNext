namespace EarTrumpet.UI.ViewModels;

// One entry of the settings window's left navigation pane: a page and the category it belongs to.
public class SettingsNavigationItemViewModel(SettingsCategoryViewModel category, SettingsPageViewModel page, string groupTitle)
{
    public SettingsCategoryViewModel Category { get; } = category;
    public SettingsPageViewModel Page { get; } = page;

    // Header the item is listed under; null for the ungrouped pages of a single category.
    public string GroupTitle { get; } = groupTitle;

    public override string ToString() => Page.Title;
}
