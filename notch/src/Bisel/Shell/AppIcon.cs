using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Bisel.Interop;

namespace Bisel.Shell;

/// <summary>Bisel's own icon (Assets/AppIcon.ico, drawn by tools/make-icon.py), for windows, About and the tray, where a dot at its foot can show a state.</summary>
public static unsafe class AppIcon
{
    /// <summary>The drawing made for <paramref name="size"/> pixels, or the next larger one made smaller.</summary>
    static BitmapSource Drawing(int size)
    {
        using var s = typeof(AppIcon).Assembly.GetManifestResourceStream("Bisel.AppIcon.ico")!;
        var all = new IconBitmapDecoder(s, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames;
        return all.Where(f => f.PixelWidth >= size).MinBy(f => f.PixelWidth) ?? all.MaxBy(f => f.PixelWidth)!;
    }

    public static BitmapSource Render(int size, Color? dot = null)
    {
        var dv = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(dv, BitmapScalingMode.HighQuality);
        using (var dc = dv.RenderOpen())
        {
            dc.DrawImage(Drawing(size), new Rect(0, 0, size, size));
            if (dot is { } color)
            {
                var r = Math.Max(2.5, size * 0.17);
                dc.DrawEllipse(new SolidColorBrush(color), new Pen(new SolidColorBrush(Color.FromRgb(0x10, 0x14, 0x20)), Math.Max(1, size / 24.0)), new Point(size - r - 0.5, size - r - 0.5), r, r);
            }
        }
        var rtb = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(dv);
        rtb.Freeze();
        return rtb;
    }

    /// <summary>Creates an HICON (caller owns it: DestroyIcon).</summary>
    public static nint CreateHIcon(int size = 32, Color? dot = null)
    {
        var bmp = Render(size, dot);
        var px = new byte[size * size * 4];
        bmp.CopyPixels(px, size * 4, 0);
        // Pbgra32 to straight alpha.
        for (var i = 0; i < px.Length; i += 4)
        {
            var a = px[i + 3];
            if (a is 0 or 255) continue;
            px[i] = (byte)Math.Min(255, px[i] * 255 / a);
            px[i + 1] = (byte)Math.Min(255, px[i + 1] * 255 / a);
            px[i + 2] = (byte)Math.Min(255, px[i + 2] * 255 / a);
        }
        var mask = new byte[size * size / 8];
        nint color, maskBmp;
        fixed (byte* p = px) color = Native.CreateBitmap(size, size, 1, 32, p);
        fixed (byte* m = mask) maskBmp = Native.CreateBitmap(size, size, 1, 1, m);
        var ii = new ICONINFO { fIcon = 1, hbmColor = color, hbmMask = maskBmp };
        var icon = Native.CreateIconIndirect(ref ii);
        Native.DeleteObject(color);
        Native.DeleteObject(maskBmp);
        return icon;
    }
}
