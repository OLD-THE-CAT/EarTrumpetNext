using System;
using System.Diagnostics;
using System.Drawing;
using System.Text;
using EarTrumpet.Extensions;
using Windows.Win32;
using Windows.Win32.System.LibraryLoader;
using Windows.Win32.UI.WindowsAndMessaging;

namespace EarTrumpet.Interop.Helpers;

public class IconHelper
{
    public static Icon LoadIconForTaskbar(string path, uint dpi)
    {
        Icon icon = null;
        if (path.StartsWith("pack://"))
        {
            using var stream = System.Windows.Application.GetResourceStream(new Uri(path)).Stream;
            icon = new Icon(stream, new Size(
                PInvoke.GetSystemMetricsForDpi(SYSTEM_METRICS_INDEX.SM_CXICON, dpi),
                PInvoke.GetSystemMetricsForDpi(SYSTEM_METRICS_INDEX.SM_CYICON, dpi)));
        }
        else
        {
            var iconIndex = 0;
            var iconPath = path.AsSpan();
            unsafe
            {
                fixed (char* iconPathPtr = iconPath)
                {
                    iconIndex = PInvoke.PathParseIconLocation(iconPathPtr);
                }
            }
            
            icon = LoadIconResource(iconPath.ToString(), iconIndex,
                PInvoke.GetSystemMetricsForDpi(SYSTEM_METRICS_INDEX.SM_CXSMICON, dpi),
                PInvoke.GetSystemMetricsForDpi(SYSTEM_METRICS_INDEX.SM_CYSMICON, dpi), true);
        }
        Trace.WriteLine($"IconHelper LoadIconForTaskbar {path} {icon?.Width}x{icon?.Height}");
        return icon;
    }

    public static Icon LoadIconResource(string path, int iconOrdinal, int cx, int cy, bool forTaskbar)
    {
        using var hModule = PInvoke.LoadLibraryEx(path, forTaskbar ? 
            LOAD_LIBRARY_FLAGS.DONT_RESOLVE_DLL_REFERENCES :
            LOAD_LIBRARY_FLAGS.LOAD_LIBRARY_AS_DATAFILE | LOAD_LIBRARY_FLAGS.LOAD_LIBRARY_AS_IMAGE_RESOURCE);
        unsafe
        {
            var rawModuleHandle = new HMODULE(hModule.DangerousGetHandle().ToPointer());
            HICON iconHandle;
            PInvoke.LoadIconWithScaleDown(rawModuleHandle, new PCWSTR((char*)iconOrdinal), cx, cy, &iconHandle);
            return Icon.FromHandle(iconHandle).AsDisposableIcon();
        }
    }

    // Size of a notification area icon at the given DPI (16 px at 100%, 20 at 125%, 24 at 150%...).
    public static int GetTrayIconSize(uint dpi) => PInvoke.GetSystemMetricsForDpi(SYSTEM_METRICS_INDEX.SM_CXSMICON, dpi);

    // Draws a vector icon (scaled from its bounds to size x size pixels) into an icon for the notification area.
    public static Icon RenderIcon(System.Windows.Media.Drawing drawing, int size)
    {
        var bounds = drawing.Bounds;
        var visual = new System.Windows.Media.DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.PushTransform(new System.Windows.Media.ScaleTransform(size / bounds.Width, size / bounds.Height));
            dc.PushTransform(new System.Windows.Media.TranslateTransform(-bounds.X, -bounds.Y));
            dc.DrawDrawing(drawing);
        }

        var target = new System.Windows.Media.Imaging.RenderTargetBitmap(size, size, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        target.Render(visual);
        var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(target));
        using var stream = new System.IO.MemoryStream();
        encoder.Save(stream);
        stream.Position = 0;
        using var bitmap = new Bitmap(stream);
        return Icon.FromHandle(bitmap.GetHicon()).AsDisposableIcon();
    }

    public static Icon ColorIcon(Icon originalIcon, double fillPercent, System.Windows.Media.Color newColor)
    {
        using var bitmap = originalIcon.ToBitmap();
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width * fillPercent; x++)
            {
                var pixel = bitmap.GetPixel(x, y);

                if (pixel.R > 220)
                {
                    bitmap.SetPixel(x, y, Color.FromArgb(pixel.A, newColor.R, newColor.G, newColor.B));
                }
            }
        }

        return Icon.FromHandle(bitmap.GetHicon()).AsDisposableIcon();
    }
}
