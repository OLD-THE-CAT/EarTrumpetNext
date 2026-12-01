using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;

namespace EarTrumpet.UI.Helpers;

/// <summary>
///     The light-dismiss layer behind the app/device popup shows the window's content blurred. It used to be a live
///     VisualBrush with a BlurEffect: EarTrumpet renders in software, so the whole window was blurred again on every
///     frame of the peak meters behind it (one CPU core at 100% while the popup was open). With the global mouse
///     wheel hook running on the same thread, that made the mouse cursor stutter. The content is now blurred once,
///     when the popup opens, and shown as a still image (behind the blur the meters' movement isn't visible anyway).
/// </summary>
public static class BlurredSnapshot
{
    // Shows a blurred picture of source as the background of target (sized like source, aligned to its top left).
    public static void Apply(FrameworkElement source, Border target, double radius)
    {
        try
        {
            target.Background = Create(source, radius) is ImageSource image
                ? new ImageBrush(image) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top }
                : null;
        }
        catch (Exception ex)
        {
            // Without the picture the layer is just the plain tint: still usable.
            System.Diagnostics.Trace.WriteLine($"BlurredSnapshot Apply: {ex}");
            target.Background = null;
        }
    }

    private static ImageSource Create(FrameworkElement source, double radius)
    {
        var width = source.ActualWidth;
        var height = source.ActualHeight;
        if (width < 1 || height < 1)
        {
            return null;
        }

        var dpi = VisualTreeHelper.GetDpi(source);
        var pixelWidth = (int)Math.Ceiling(width * dpi.DpiScaleX);
        var pixelHeight = (int)Math.Ceiling(height * dpi.DpiScaleY);

        // Through a VisualBrush, so the source's own offset in its parent doesn't shift the picture.
        var content = new DrawingVisual();
        using (var dc = content.RenderOpen())
        {
            dc.DrawRectangle(new VisualBrush(source) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top }, null, new Rect(0, 0, width, height));
        }
        var sharp = new RenderTargetBitmap(pixelWidth, pixelHeight, dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
        sharp.Render(content);
        sharp.Freeze();

        var blurred = new Image
        {
            Source = sharp,
            Stretch = Stretch.Fill,
            Width = width,
            Height = height,
            Effect = new BlurEffect { Radius = radius, KernelType = KernelType.Gaussian, RenderingBias = RenderingBias.Performance },
        };
        blurred.Measure(new Size(width, height));
        blurred.Arrange(new Rect(0, 0, width, height));

        var result = new RenderTargetBitmap(pixelWidth, pixelHeight, dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
        result.Render(blurred);
        result.Freeze();
        return result;
    }
}
