using EarTrumpet.DataModel.Audio;
using EarTrumpet.Extensions;
using EarTrumpet.UI.Helpers;
using System.Windows.Input;

namespace EarTrumpet.UI.ViewModels;

public class AudioSessionViewModel : BindableBase
{
    private readonly IStreamWithVolumeControl _stream;
    private bool _isAbsMuted;

    public AudioSessionViewModel(IStreamWithVolumeControl stream)
    {
        _stream = stream;
        _stream.PropertyChanged += Stream_PropertyChanged;

        _isAbsMuted = false;

        ToggleMute = new RelayCommand(() => IsMuted = !IsMuted);
    }

    ~AudioSessionViewModel()
    {
        _stream.PropertyChanged -= Stream_PropertyChanged;
    }

    private void Stream_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        RaisePropertyChanged(e.PropertyName);
        if (e.PropertyName == nameof(IsMuted))
        {
            RaisePropertyChanged(nameof(ToggleMuteText));
        }
    }

    public string Id => _stream.Id;
    public ICommand ToggleMute { get; }

    // What screen readers say for an app or device: "Muted - Name", or the volume and the name. On the logarithmic scale
    // Volume is in dB, so it says dB with one decimal (as the tray tooltip) instead of calling raw dB a percentage.
    protected string FormatAccessibleName(string displayName)
    {
        if (IsMuted)
        {
            return Properties.Resources.AppOrDeviceMutedFormatAccessibleText.Replace("{Name}", displayName);
        }

        return App.Settings.UseLogarithmicVolume
            ? Properties.Resources.AppOrDeviceDbFormatAccessibleText.Replace("{Name}", displayName)
                .Replace("{Volume}", Volume.ToString("0.0", System.Globalization.CultureInfo.CurrentCulture))
            : Properties.Resources.AppOrDeviceFormatAccessibleText.Replace("{Name}", displayName)
                .Replace("{Volume}", Volume.ToString(System.Globalization.CultureInfo.CurrentCulture));
    }

    // Tooltip of the mute button (the app or device icon): what a click does.
    public string ToggleMuteText => IsMuted ? Properties.Resources.UnmuteToolTip : Properties.Resources.MuteToolTip;
    public bool IsMuted
    {
        get => _stream.IsMuted;
        set => _stream.IsMuted = value;
    }

    public bool IsAbsMuted
    {
        get => _isAbsMuted;
        set => _isAbsMuted = value;
    }

    // For compatibility reasons, we use 0-100 for linear volume,
    // and negative number for logarithmic volume.
    public float Volume
    {
        get => App.Settings.UseLogarithmicVolume
            ? _stream.Volume
            : _stream.Volume.ToVolumeInt();
        set => _stream.Volume = App.Settings.UseLogarithmicVolume
            ? value
            : value / 100f;
    }
    public virtual float PeakValue1 => _stream.PeakValue1;
    public virtual float PeakValue2 => _stream.PeakValue2;

    public virtual void UpdatePeakValueForeground()
    {
        RaisePropertyChanged(nameof(PeakValue1));
        RaisePropertyChanged(nameof(PeakValue2));
    }
}
