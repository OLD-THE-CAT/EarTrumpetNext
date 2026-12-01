using EarTrumpet.Extensibility.Hosting;
using EarTrumpet.UI.Helpers;
using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace EarTrumpet.UI.ViewModels;

internal class FocusedDeviceViewModel : IFocusedViewModel
{
    public event Action RequestClose;

    public string DisplayName { get; }
    public ObservableCollection<ToolbarItemViewModel> Toolbar { get; }

    public ObservableCollection<object> Addons { get; }

    // Shown when an add-on has something for the device, or when the device can be hidden from the flyout.
    public bool IsApplicable => (Addons != null && Addons.Count > 0) || _canHide;

    private readonly bool _canHide;

    // hide: hides the device from the volume flyout; null in the mixer and for the default device.
    public FocusedDeviceViewModel(DeviceCollectionViewModel mainViewModel, DeviceViewModel device, Action hide = null)
    {
        DisplayName = device.DisplayName;
        Toolbar =
        [
            new ToolbarItemViewModel
            {
                GlyphFontSize = 10,
                DisplayName = Properties.Resources.CloseButtonAccessibleText,
                Glyph = "\uE8BB",
                Command = new RelayCommand(() => RequestClose.Invoke())
            },
        ];

        _canHide = hide != null;
        if (_canHide)
        {
            Toolbar.Insert(0, new ToolbarItemViewModel
            {
                GlyphFontSize = 16,
                DisplayName = Properties.Resources.HideInFlyoutButtonText,
                Glyph = "\uED1A",
                Command = new RelayCommand(() =>
                {
                    RequestClose.Invoke();
                    hide();
                }),
            });
        }

        var contentItems = AddonManager.Host.DeviceContentItems;
        if (contentItems != null)
        {
            Addons = new ObservableCollection<object>(contentItems.Select(a => a.GetContentForDevice(device.Id, () => RequestClose.Invoke())).Where(a => a != null).ToArray());

            var menuItems = contentItems.SelectMany(a => a.GetContextMenuItemsForDevice(device.Id)).Where(m => m != null);
            if (menuItems.Any())
            {
                Toolbar.Insert(0, new ToolbarItemViewModel
                {
                    GlyphFontSize = 16,
                    DisplayName = Properties.Resources.MoreCommandsAccessibleText,
                    Glyph = "\uE10C",
                    Menu = new ObservableCollection<ContextMenuItem>(menuItems)
                });
            }
        }
    }

    public void Closing() { }
}
