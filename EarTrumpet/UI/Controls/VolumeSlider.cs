using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using EarTrumpet.UI.Helpers;

namespace EarTrumpet.UI.Controls;

public class VolumeSlider : Slider
{
    public float PeakValue1
    {
        get { return (float)this.GetValue(PeakValue1Property); }
        set { this.SetValue(PeakValue1Property, value); }
    }
    public static readonly DependencyProperty PeakValue1Property = DependencyProperty.Register(
      "PeakValue1", typeof(float), typeof(VolumeSlider), new PropertyMetadata(0f, new PropertyChangedCallback(PeakValueChanged)));

    public float PeakValue2
    {
        get { return (float)this.GetValue(PeakValue2Property); }
        set { this.SetValue(PeakValue2Property, value); }
    }
    public static readonly DependencyProperty PeakValue2Property = DependencyProperty.Register(
      "PeakValue2", typeof(float), typeof(VolumeSlider), new PropertyMetadata(0f, new PropertyChangedCallback(PeakValueChanged)));

    public bool UseCustomRange
    {
        get { return (bool)this.GetValue(UseCustomRangeProperty); }
        set { this.SetValue(UseCustomRangeProperty, value); }
    }
    public static readonly DependencyProperty UseCustomRangeProperty = DependencyProperty.Register(
      "UseCustomRange", typeof(bool), typeof(VolumeSlider), new PropertyMetadata(false));

    // The slider is a microphone's or one of its apps' (bound by the app and device views): the mouse wheel then
    // changes the volume by the microphones' step (Settings > Mouse) instead of the playback one.
    public bool IsRecording
    {
        get { return (bool)this.GetValue(IsRecordingProperty); }
        set { this.SetValue(IsRecordingProperty, value); }
    }
    public static readonly DependencyProperty IsRecordingProperty = DependencyProperty.Register(
      "IsRecording", typeof(bool), typeof(VolumeSlider), new PropertyMetadata(false));

    // The app or device this slider controls is muted (bound by the app and device views).
    public bool IsMuted
    {
        get { return (bool)this.GetValue(IsMutedProperty); }
        set { this.SetValue(IsMutedProperty, value); }
    }
    public static readonly DependencyProperty IsMutedProperty = DependencyProperty.Register(
      "IsMuted", typeof(bool), typeof(VolumeSlider), new PropertyMetadata(false, (d, __) => ((VolumeSlider)d).UpdateShowsMutedColor()));

    // True while muted and Settings > Appearance > "Red volume slider when muted" is on: the slider templates then draw
    // the filled part and the knob in the muted red. Attached, so the templates (TargetType Slider) can trigger on it.
    public static bool GetShowsMutedColor(DependencyObject obj) => (bool)obj.GetValue(ShowsMutedColorProperty);
    public static void SetShowsMutedColor(DependencyObject obj, bool value) => obj.SetValue(ShowsMutedColorProperty, value);
    public static readonly DependencyProperty ShowsMutedColorProperty = DependencyProperty.RegisterAttached(
      "ShowsMutedColor", typeof(bool), typeof(VolumeSlider), new PropertyMetadata(false));

    private void UpdateShowsMutedColor() => SetShowsMutedColor(this, IsMuted && App.Settings.ColorMutedSliders);

    private void ColorMutedSlidersChangedHandler(object sender, bool e) => UpdateShowsMutedColor();



    private Border _peakMeter1;
    private Border _peakMeter2;
    private Thumb _thumb;
    private Point _lastMousePosition;
    private readonly MouseWheelAccumulator _wheel = new();

    public VolumeSlider() : base()
    {
        PreviewTouchDown += OnTouchDown;
        PreviewMouseDown += OnMouseDown;
        TouchUp += OnTouchUp;
        MouseUp += OnMouseUp;
        TouchMove += OnTouchMove;
        MouseMove += OnMouseMove;
        MouseWheel += OnMouseWheel;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void UseLogarithmicVolumeChangedHandler(object sender, EventArgs e)
    {
        UpdateVolumeRange();
        SizeOrVolumeOrPeakValueChanged();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Subscribe while loaded (and again after every reload): App.Settings lives for the whole session.
        App.Settings.UseLogarithmicVolumeChanged -= UseLogarithmicVolumeChangedHandler;
        App.Settings.UseLogarithmicVolumeChanged += UseLogarithmicVolumeChangedHandler;
        App.Settings.ColorMutedSlidersChanged -= ColorMutedSlidersChangedHandler;
        App.Settings.ColorMutedSlidersChanged += ColorMutedSlidersChangedHandler;
        UpdateShowsMutedColor();
        _dpiScale = System.Windows.Media.VisualTreeHelper.GetDpi(this).DpiScaleX;
        FindTemplateParts();
        UseLogarithmicVolumeChangedHandler(null, new EventArgs());
    }

    // The template is swapped at runtime when the visual style changes (classic <-> Windows 11),
    // so the parts must be looked up again or we keep sizing the old, detached peak meters.
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        FindTemplateParts();
        SizeOrVolumeOrPeakValueChanged();
    }

    private void FindTemplateParts()
    {
        _thumb = GetTemplateChild("SliderThumb") as Thumb;
        _peakMeter1 = GetTemplateChild("PeakMeter1") as Border;
        _peakMeter2 = GetTemplateChild("PeakMeter2") as Border;
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        App.Settings.UseLogarithmicVolumeChanged -= UseLogarithmicVolumeChangedHandler;
        App.Settings.ColorMutedSlidersChanged -= ColorMutedSlidersChangedHandler;
    }

    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        var ret = base.ArrangeOverride(arrangeBounds);
        SizeOrVolumeOrPeakValueChanged();
        return ret;
    }

    private static void PeakValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((VolumeSlider)d).SizeOrVolumeOrPeakValueChanged();
    }

    private void UpdateVolumeRange()
    {
        if (UseCustomRange) return;

        if (App.Settings.UseLogarithmicVolume)
        {
            Minimum = App.Settings.LogarithmicVolumeMinDb;
            Maximum = 0f;
            TickFrequency = 0.1;
        }
        else
        {
            Minimum = 0f;
            Maximum = 100f;
            TickFrequency = 1;
        }
    }

    private void SizeOrVolumeOrPeakValueChanged()
    {
        var thumbWidth = _thumb?.ActualWidth ?? 0;

        if (_peakMeter1 != null)
        {
            SetPeakMeterWidth(_peakMeter1, App.Settings.UseLogarithmicVolume
                ? (ActualWidth - thumbWidth) * (PeakValue1 - Value / Minimum)
                : (ActualWidth - thumbWidth) * PeakValue1 * (Value / 100f));
        }

        if (_peakMeter2 != null)
        {
            SetPeakMeterWidth(_peakMeter2, App.Settings.UseLogarithmicVolume
                ? (ActualWidth - thumbWidth) * (PeakValue2 - Value / Minimum)
                : (ActualWidth - thumbWidth) * PeakValue2 * (Value / 100f));
        }
    }

    // Whole device pixels: a change smaller than a pixel would redraw the (layered, software rendered) window for
    // nothing visible, and the meters change many times a second.
    private void SetPeakMeterWidth(Border meter, double width)
    {
        var scale = _dpiScale > 0 ? _dpiScale : 1;
        width = Math.Round(Math.Max(0, width) * scale) / scale;
        if (meter.Width != width)
        {
            meter.Width = width;
        }
    }

    private double _dpiScale;

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        _dpiScale = newDpi.DpiScaleX;
    }

    private void OnTouchDown(object sender, TouchEventArgs e)
    {
        VisualStateManager.GoToState((FrameworkElement)sender, "Pressed", true);

        SetPositionByControlPoint(e.GetTouchPoint(this).Position);
        CaptureTouch(e.TouchDevice);

        e.Handled = true;
    }

    private void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            _lastMousePosition = e.GetPosition(this);
            VisualStateManager.GoToState((FrameworkElement)sender, "Pressed", true);

            if (_thumb?.IsMouseOver != true)
            {
                SetPositionByControlPoint(_lastMousePosition);
            }

            CaptureMouse();
            e.Handled = true;
        }
    }

    private void OnTouchUp(object sender, TouchEventArgs e)
    {
        VisualStateManager.GoToState((FrameworkElement)sender, "Normal", true);

        ReleaseTouchCapture(e.TouchDevice);
        e.Handled = true;
    }

    private void OnMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (IsMouseCaptured)
        {
            // If the point is outside of the control, clear the hover state.
            var rcSlider = new Rect(0, 0, ActualWidth, ActualHeight);
            if (!rcSlider.Contains(e.GetPosition(this)))
            {
                VisualStateManager.GoToState((FrameworkElement)sender, "Normal", true);
            }

            ReleaseMouseCapture();
            e.Handled = true;
        }
    }

    private void OnTouchMove(object sender, TouchEventArgs e)
    {
        if (AreAnyTouchesCaptured)
        {
            SetPositionByControlPoint(e.GetTouchPoint(this).Position);
            e.Handled = true;
        }
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        var mousePosition = e.GetPosition(this);
        if (IsMouseCaptured && mousePosition != _lastMousePosition)
        {
            _lastMousePosition = mousePosition;
            SetPositionByControlPoint(e.GetPosition(this));
        }
    }

    private void OnMouseWheel(object sender, MouseWheelEventArgs e)
    {
        var notches = _wheel.AddDelta(e.Delta);
        if (notches != 0)
        {
            ChangePositionByAmount(notches * VolumeStep.Of(IsRecording, Minimum, Maximum));
        }
        e.Handled = true;
    }

    public void SetPositionByControlPoint(Point point)
    {
        var percent = point.X / ActualWidth;
        Value = App.Settings.UseLogarithmicVolume
            ? Bound(Math.Round(Minimum + percent * (Maximum - Minimum), 1))
            : Bound(Minimum + (Maximum - Minimum) * percent);
    }

    public void ChangePositionByAmount(double amount)
    {
        Value = Bound(Value + amount);
    }

    public double Bound(double val)
    {
        return Math.Max(Minimum, Math.Min(Maximum, val));
    }
}
