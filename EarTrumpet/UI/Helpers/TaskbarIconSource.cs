using EarTrumpet.DataModel;
using EarTrumpet.DataModel.WindowsAudio;
using EarTrumpet.Interop;
using EarTrumpet.Interop.Helpers;
using EarTrumpet.UI.ViewModels;
using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Media;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;

namespace EarTrumpet.UI.Helpers;

public class TaskbarIconSource : IShellNotifyIconSource
{
    private enum IconKind
    {
        EarTrumpet,
        EarTrumpet_LightTheme,
        Muted,
        SpeakerZeroBars,
        SpeakerOneBar,
        SpeakerTwoBars,
        SpeakerThreeBars,
        NoDevice,
    }

    public event Action<IShellNotifyIconSource> Changed;

    public Icon Current { get; private set; }

    private readonly DeviceCollectionViewModel _collection;
    private readonly AppSettings _settings;
    private bool _isMouseOver;
    private string _hash;
    private IconKind _kind;
    private AudioDeviceType _deviceType;

    public TaskbarIconSource(DeviceCollectionViewModel collection, AppSettings settings)
    {
        _collection = collection;
        _settings = settings;

        _settings.TrayIconStyleChanged += (_, __) => CheckForUpdate();
        collection.TrayPropertyChanged += OnTrayPropertyChanged;

        OnTrayPropertyChanged();
    }

    public void OnMouseOverChanged(bool isMouseOver)
    {
        _isMouseOver = isMouseOver;
        CheckForUpdate();
    }

    public void CheckForUpdate()
    {
        var nextHash = GetHash();
        if (nextHash != _hash)
        {
            Trace.WriteLine($"TaskbarIconSource Changed: {nextHash}");
            _hash = nextHash;
            using (var old = Current)
            {
                Current = SelectAndLoadIcon(_kind);
                Changed?.Invoke(this);
            }
        }
    }

    private void OnTrayPropertyChanged()
    {
        _kind = IconKindFromDeviceCollection(_collection);
        _deviceType = _collection.Default?.DeviceType ?? AudioDeviceType.Speakers;
        CheckForUpdate();
    }

    private Icon SelectAndLoadIcon(IconKind kind)
    {
        var style = _settings.TrayIconStyle;
        if (style == TrayIconStyle.Legacy)
        {
            kind = IconKind.EarTrumpet;
        }
        else if (kind != IconKind.EarTrumpet)
        {
            try
            {
                return RenderVectorIcon(style, kind);
            }
            catch (Exception ex)
            {
                // Fall back to the speaker icons of Windows itself (SndVolSSO.dll) below.
                Trace.WriteLine($"TaskbarIconSource RenderVectorIcon: {ex}");
            }
        }

        try
        {
            if (System.Windows.SystemParameters.HighContrast)
            {
                using (var icon = LoadIcon(kind))
                {
                    return ColorIconForHighContrast(icon, kind, _isMouseOver);
                }
            }
            else if (SystemSettings.IsTaskbarLightTheme)
            {
                if (kind == IconKind.EarTrumpet)
                {
                    return LoadIcon(IconKind.EarTrumpet_LightTheme);
                }
                else
                {
                    using (var icon = LoadIcon(kind))
                    {
                        return ColorIconForLightTheme(icon, kind);
                    }
                }
            }
            else
            {
                return LoadIcon(kind);
            }
        }
        // Legacy fallback if SndVolSSD.dll icons are unavailable.
        catch (Exception ex) when (kind != IconKind.EarTrumpet)
        {
            Trace.WriteLine($"TaskbarIconSource LoadIcon: {ex}");
            return SelectAndLoadIcon(IconKind.EarTrumpet);
        }
    }

    private static Icon LoadIcon(IconKind kind)
    {
        var dpi = WindowsTaskbar.Dpi;
        switch (kind)
        {
            case IconKind.EarTrumpet:
                return IconHelper.LoadIconForTaskbar((string)App.Current.Resources["EarTrumpetIconDark"], dpi);
            case IconKind.EarTrumpet_LightTheme:
                return IconHelper.LoadIconForTaskbar((string)App.Current.Resources["EarTrumpetIconLight"], dpi);
            case IconKind.Muted:
                return IconHelper.LoadIconForTaskbar(SndVolSSO.GetPath(SndVolSSO.IconId.Muted), dpi);
            case IconKind.NoDevice:
                return IconHelper.LoadIconForTaskbar(SndVolSSO.GetPath(SndVolSSO.IconId.NoDevice), dpi);
            case IconKind.SpeakerZeroBars:
                return IconHelper.LoadIconForTaskbar(SndVolSSO.GetPath(SndVolSSO.IconId.SpeakerZeroBars), dpi);
            case IconKind.SpeakerOneBar:
                return IconHelper.LoadIconForTaskbar(SndVolSSO.GetPath(SndVolSSO.IconId.SpeakerOneBar), dpi);
            case IconKind.SpeakerTwoBars:
                return IconHelper.LoadIconForTaskbar(SndVolSSO.GetPath(SndVolSSO.IconId.SpeakerTwoBars), dpi);
            case IconKind.SpeakerThreeBars:
                return IconHelper.LoadIconForTaskbar(SndVolSSO.GetPath(SndVolSSO.IconId.SpeakerThreeBars), dpi);
            default: throw new NotImplementedException();
        }
    }

    // Settings > Appearance > Tray icon, other than the legacy icon: vector icons from UI\Icons\TrayIcons.xaml drawn at
    // the exact tray size, the same ones Settings shows. The speakers follow the volume and mute like the Windows one;
    // the monochrome icons take the taskbar's text color, the colored ones are always the same.
    private Icon RenderVectorIcon(TrayIconStyle style, IconKind kind)
    {
        var size = IconHelper.GetTrayIconSize(WindowsTaskbar.Dpi);
        var speaker = kind switch
        {
            IconKind.Muted => "SpeakerMute",
            IconKind.NoDevice => "SpeakerOff",
            IconKind.SpeakerZeroBars => "Speaker0",
            IconKind.SpeakerOneBar => "Speaker1",
            _ => "Speaker2",
        };
        switch (style)
        {
            case TrayIconStyle.System: return RenderMonochromeIcon($"TrayIcon.Outline.{speaker}", size);
            case TrayIconStyle.FilledSpeaker: return RenderMonochromeIcon($"TrayIcon.{speaker}", size);
            // The kind of the default device. Muted or no device: the crossed-out speaker of the Windows style (Fluent has
            // no crossed-out headphones, headset or display); speakers follow the volume like it.
            case TrayIconStyle.ByDeviceType when kind is IconKind.Muted or IconKind.NoDevice || _deviceType == AudioDeviceType.Speakers:
                return RenderMonochromeIcon($"TrayIcon.Outline.{speaker}", size);
            case TrayIconStyle.ByDeviceType when _deviceType == AudioDeviceType.Headphones: return RenderMonochromeIcon("TrayIcon.Outline.Headphones", size);
            case TrayIconStyle.ByDeviceType when _deviceType == AudioDeviceType.Headset: return RenderMonochromeIcon("TrayIcon.Outline.Headset", size);
            case TrayIconStyle.ByDeviceType: return RenderMonochromeIcon("TrayIcon.Outline.DesktopSpeaker", size, design: 20);
            case TrayIconStyle.HeadphonesWave: return RenderMonochromeIcon("TrayIcon.HeadphonesWave", size);
            case TrayIconStyle.SoundWave: return RenderMonochromeIcon("TrayIcon.SoundWave", size);
        }

        var key = style switch
        {
            TrayIconStyle.Headphones => $"TrayIcon.Headphones_{NearestDesign(size, 20, 24)}",
            TrayIconStyle.Megaphone => $"TrayIcon.Megaphone_{NearestDesign(size, 16, 20, 24)}",
            TrayIconStyle.Sliders => $"TrayIcon.Sliders_{NearestDesign(size, 16, 20, 24)}",
            _ => throw new NotImplementedException(style.ToString()),
        };
        return IconHelper.RenderIcon(((DrawingImage)App.Current.FindResource(key)).Drawing, size);
    }

    // A 16 px design ("{name}_16") in the taskbar's text color, scaled to the tray size. Drawn a third of a unit bolder:
    // its 1 unit lines become 4/3 px per 16 px of tray size, as thick as in the Settings list (which stretches the icon
    // to its box), instead of the thin 1 px lines of a larger design drawn at its own size. An icon that only has a
    // larger design (the desktop speaker: 20 px) gets the same third of a unit: more ran its small sound waves together.
    private Icon RenderMonochromeIcon(string name, int size, int design = 16)
    {
        var geometry = (Geometry)App.Current.FindResource($"{name}_{design}");
        var color = System.Windows.SystemParameters.HighContrast
            ? (_isMouseOver ? System.Windows.SystemColors.HighlightTextColor : System.Windows.SystemColors.WindowTextColor)
            : SystemSettings.IsTaskbarLightTheme ? Colors.Black : Colors.White;
        var brush = new SolidColorBrush(color);

        // The transparent frame keeps the icon's own padding when it is scaled to the tray size; the clip keeps the
        // bolder outline from growing the bounds.
        var frame = new RectangleGeometry(new System.Windows.Rect(0, 0, design, design));
        var drawing = new DrawingGroup { ClipGeometry = frame };
        drawing.Children.Add(new GeometryDrawing(Brushes.Transparent, null, frame));
        drawing.Children.Add(new GeometryDrawing(brush, new System.Windows.Media.Pen(brush, 1.0 / 3) { LineJoin = PenLineJoin.Round }, geometry));
        return IconHelper.RenderIcon(drawing, size);
    }

    // The smallest design that is at least as large as the tray icon (so it is only scaled down), else the largest.
    private static int NearestDesign(int size, params int[] designs)
    {
        foreach (var design in designs)
        {
            if (design >= size)
            {
                return design;
            }
        }
        return designs[^1];
    }

    private string GetHash() =>
        $"kind={_kind} " +
        $"type={_deviceType} " +
        $"{(System.Windows.SystemParameters.HighContrast ? $"hc=true mouse={_isMouseOver} " : "")}" +
        $"dpi={WindowsTaskbar.Dpi} " +
        $"isSysLight={SystemSettings.IsTaskbarLightTheme} " +
        $"style={_settings.TrayIconStyle}";

    // Only fill part of the icon, so we can preserve the red X.
    private static double GetIconFillPercent(IconKind kind) => kind == IconKind.NoDevice ? 0.4 : 1;

    private static Icon ColorIconForLightTheme(Icon darkIcon, IconKind kind)
    {
        return IconHelper.ColorIcon(darkIcon, GetIconFillPercent(kind), System.Windows.Media.Colors.Black);
    }

    private static Icon ColorIconForHighContrast(Icon darkIcon, IconKind kind, bool isMouseOver)
    {
        return IconHelper.ColorIcon(darkIcon, GetIconFillPercent(kind),
            isMouseOver ? System.Windows.SystemColors.HighlightTextColor : System.Windows.SystemColors.WindowTextColor);
    }

    private static IconKind IconKindFromDeviceCollection(DeviceCollectionViewModel collectionViewModel)
    {
        if (collectionViewModel.Default != null)
        {
            switch (collectionViewModel.Default.IconKind)
            {
                case DeviceViewModel.DeviceIconKind.Mute:
                    return IconKind.Muted;
                case DeviceViewModel.DeviceIconKind.Bar0:
                    return IconKind.SpeakerZeroBars;
                case DeviceViewModel.DeviceIconKind.Bar1:
                    return IconKind.SpeakerOneBar;
                case DeviceViewModel.DeviceIconKind.Bar2:
                    return IconKind.SpeakerTwoBars;
                case DeviceViewModel.DeviceIconKind.Bar3:
                    return IconKind.SpeakerThreeBars;
                default: throw new NotImplementedException();
            }
        }
        return IconKind.NoDevice;
    }
}
