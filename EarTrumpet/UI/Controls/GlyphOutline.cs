using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace EarTrumpet.UI.Controls;

/// <summary>
///     Draws a font glyph as a filled outline instead of as text, at the place a TextBlock with the same text and font
///     draws it. WPF draws the thin strokes of an icon font as text lighter and more angular than Windows 11 does;
///     as an outline the glyph is smoothed like any shape, close to the icons in Windows Settings.
/// </summary>
public class GlyphOutline : FrameworkElement
{
    // The outline is also traced with a pen this wide (a share of the font size), so the strokes come out as heavy as
    // Windows 11 draws them in Settings (compared side by side at 125%: 1% of the font size matched best).
    private const double EmboldenPerEm = 0.01;

    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(GlyphOutline),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnGlyphChanged));

    public static readonly DependencyProperty FontFamilyProperty = DependencyProperty.Register(
        nameof(FontFamily), typeof(FontFamily), typeof(GlyphOutline),
        new FrameworkPropertyMetadata(SystemFonts.MessageFontFamily, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnGlyphChanged));

    public static readonly DependencyProperty FontSizeProperty = DependencyProperty.Register(
        nameof(FontSize), typeof(double), typeof(GlyphOutline),
        new FrameworkPropertyMetadata(12.0, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnGlyphChanged));

    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill), typeof(Brush), typeof(GlyphOutline),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public FontFamily FontFamily
    {
        get => (FontFamily)GetValue(FontFamilyProperty);
        set => SetValue(FontFamilyProperty, value);
    }

    public double FontSize
    {
        get => (double)GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    public Brush Fill
    {
        get => (Brush)GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    private Geometry _geometry;
    private Size _size;

    private static void OnGlyphChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((GlyphOutline)d)._geometry = null;

    private void EnsureGeometry()
    {
        if (_geometry != null || string.IsNullOrEmpty(Text) || FontFamily == null)
        {
            return;
        }

        // Same layout box as a TextBlock (advance width x line height), so the glyph lands where the text would.
        var text = new FormattedText(Text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(FontFamily, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
            FontSize, Brushes.Black, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        _size = new Size(text.WidthIncludingTrailingWhitespace, text.Height);
        _geometry = text.BuildGeometry(new Point(0, 0));
        _geometry.Freeze();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        EnsureGeometry();
        return _geometry == null ? default : _size;
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        EnsureGeometry();
        if (_geometry != null && Fill != null)
        {
            drawingContext.DrawGeometry(Fill, new Pen(Fill, FontSize * EmboldenPerEm) { LineJoin = PenLineJoin.Round }, _geometry);
        }
    }
}
