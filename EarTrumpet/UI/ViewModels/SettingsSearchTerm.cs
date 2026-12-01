namespace EarTrumpet.UI.ViewModels;

// A setting the settings search can find. Title is the text shown on the page (the search scrolls to it);
// Keywords is more text that should also find it (description, the choices of a drop-down list, ...).
public record SettingsSearchTerm(string Title, string Keywords = null);
