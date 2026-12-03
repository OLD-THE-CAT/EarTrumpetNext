using System.Collections.Generic;
using System.Windows.Input;

namespace EarTrumpet.UI.ViewModels;

public class ContextMenuItem
{
    public string Glyph { get; set; } = "\xE0E7"; // Checkmark
    public string DisplayName { get; set; }
    public ICommand Command { get; set; }
    public bool IsChecked { get; set; }
    public IEnumerable<ContextMenuItem> Children { get; set; }
    public bool IsEnabled { get; set; } = true;
    // An icon left of the text (a 20 px FluentIcon geometry), in the column of the check mark; not shown while checked.
    public System.Windows.Media.Geometry Icon { get; set; }
}

public class ContextMenuSeparator : ContextMenuItem
{
}