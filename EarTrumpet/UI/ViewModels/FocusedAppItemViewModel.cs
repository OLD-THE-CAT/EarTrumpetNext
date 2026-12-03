using EarTrumpet.Extensibility.Hosting;
using EarTrumpet.UI.Helpers;
using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace EarTrumpet.UI.ViewModels;

public class FocusedAppItemViewModel : IFocusedViewModel
{
    public event Action RequestClose;

    public IAppItemViewModel App { get; }
    public ObservableCollection<ToolbarItemViewModel> Toolbar { get; }
    public string DisplayName => App.DisplayName;
    public ObservableCollection<object> Addons { get; }

    // hide: hides the app from the volume flyout; null in the mixer, which has no Hide button.
    public FocusedAppItemViewModel(DeviceCollectionViewModel parent, IAppItemViewModel app, Action hide = null)
    {
        App = app;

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

        if (hide != null)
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

        if (app.IsMovable)
        {
            var persistedDeviceId = app.PersistedOutputDevice;

            var items = parent.AllDevices.Select(dev => new ContextMenuItem
            {
                DisplayName = dev.DisplayName,
                Command = new RelayCommand(() =>
                {
                    parent.MoveAppToDevice(app, dev);
                    RequestClose.Invoke();
                }),
                IsChecked = (dev.Id == persistedDeviceId),
            }).ToList();

            // Assigned to a device that isn't connected now: Windows plays the app on the default device meanwhile and
            // moves it back when the device returns. Show that device, checked and marked "not connected", so the menu
            // says why. Not clickable: an app can't be assigned to a missing device (AudioDeviceManager.SetDefaultEndPoint).
            if (!string.IsNullOrWhiteSpace(persistedDeviceId) && !parent.AllDevices.Any(dev => dev.Id == persistedDeviceId))
            {
                var name = parent.GetDeviceDisplayName(persistedDeviceId) ?? Properties.Resources.MoveMenuUnknownDeviceText;
                items.Add(new ContextMenuItem
                {
                    DisplayName = string.Format(Properties.Resources.MoveMenuNotConnectedDeviceFormat, name),
                    IsChecked = true,
                    IsEnabled = false,
                });
            }

            items.Insert(0, new ContextMenuItem
            {
                DisplayName = parent.IsRecording ? Properties.Resources.DefaultRecordingDeviceText : Properties.Resources.DefaultDeviceText,
                IsChecked = (string.IsNullOrWhiteSpace(persistedDeviceId)),
                Command = new RelayCommand(() =>
                {
                    parent.MoveAppToDevice(app, null);
                    RequestClose.Invoke();
                }),
            });
            items.Insert(1, new ContextMenuSeparator());
            Toolbar.Insert(0, new ToolbarItemViewModel
            {
                GlyphFontSize = 16,
                DisplayName = Properties.Resources.MoveButtonAccessibleText,
                Glyph = "\uE8AB",
                Menu = new ObservableCollection<ContextMenuItem>(items)
            });
        }

        var contentItems = AddonManager.Host.AppContentItems;
        if (contentItems != null)
        {
            Addons = new ObservableCollection<object>(contentItems.Select(a => a.GetContentForApp(App.Parent.Id, App.Id, () => RequestClose.Invoke())).ToArray());

            var menuItems = contentItems.SelectMany(a => a.GetContextMenuItemsForApp(app.Parent.Id, app.AppId));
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

    public void Closing()
    {

    }
}
