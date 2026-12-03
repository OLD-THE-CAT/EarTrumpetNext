using EarTrumpet.Extensions;
using EarTrumpet.Actions.DataModel;
using EarTrumpet.Actions.DataModel.Serialization;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls.Primitives;
using EarTrumpet.DataModel.WindowsAudio;

namespace EarTrumpet.Actions.ViewModel;

public class DeviceListViewModel : BindableBase
{
    [Flags]
    public enum DeviceListKind
    {
        Playback = 0,
        Recording = 1,
        DefaultPlayback = 2
    }

    public ObservableCollection<DeviceViewModelBase> All { get; }

    public void OnInvoked(object sender, DeviceViewModelBase vivewModel)
    {
        _part.Device = MakeDevice(vivewModel);
        RaisePropertyChanged("");  // Signal change so ToString will be called.

        var popup = ((DependencyObject)sender).FindVisualParent<Popup>();
        popup.IsOpen = false;
    }

    private IPartWithDevice _part;

    public DeviceListViewModel(IPartWithDevice part, DeviceListKind flags)
    {
        _part = part;
        All = [];
        GetDevices(flags);

        if (_part.Device == null && All.Count > 0)
        {
            _part.Device = MakeDevice(All[0]);
        }
    }

    // The name is kept with the id: Windows may give the device a new id later (Device.Find).
    private static Device MakeDevice(DeviceViewModelBase viewModel) =>
        new() { Id = viewModel.Id, Kind = viewModel.Kind, Name = viewModel.Id == null ? null : viewModel.DisplayName };

    public override string ToString()
    {
        var device = _part.Device;
        var existing = All.FirstOrDefault(d => d.Id == device?.Id) ??
            (string.IsNullOrEmpty(device?.Name) ? null : All.FirstOrDefault(d => d.Id != null && d.DisplayName == device.Name));
        if (existing != null)
        {
            return existing.DisplayName;
        }

        // Not connected now: its name when it was picked (actions saved before kept only the id).
        return string.IsNullOrEmpty(device?.Name) ? device?.Id : device.Name;
    }

    private void GetDevices(DeviceListKind flags)
    {
        var isRecording = (flags & DeviceListKind.Recording) == DeviceListKind.Recording;

        if ((flags & DeviceListKind.DefaultPlayback) == DeviceListKind.DefaultPlayback)
        {
            All.Add(new DefaultPlaybackDeviceViewModel());
        }

        foreach (var device in WindowsAudioFactory.Create(AudioDeviceKind.Playback).Devices.OrderBy(d => d.DisplayName))
        {
            All.Add(new DeviceViewModel(device));
        }

        if (isRecording)
        {
            foreach (var device in WindowsAudioFactory.Create(AudioDeviceKind.Recording).Devices.OrderBy(d => d.DisplayName))
            {
                All.Add(new DeviceViewModel(device));
            }
        }
    }
}
