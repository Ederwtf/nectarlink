using System.Runtime.CompilerServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Bisel.Core;

namespace Bisel.Theme;

/// <summary>The color a cover is remembered by: the most vivid one there is enough of, made light enough to read on black. Read once per picture, from 16 × 16 pixels.</summary>
internal static class CoverTint
{
    static readonly ConditionalWeakTable<ImageSource, object> Known = [];
    static readonly Color Plain = Color.FromRgb(0xE4, 0xE4, 0xE8);

    /// <summary>For lines, bars and glyphs on black or dark glass: at least 4.5:1 on black.</summary>
    public static Color Of(ImageSource? cover)
    {
        if (cover is not BitmapSource picture) return Plain;
        if (Known.TryGetValue(picture, out var known)) return (Color)known;
        var c = Plain;
        try { c = Contrast.Lifted(Read(picture), [Color.FromRgb(0x24, 0x24, 0x26)]); }
        catch (Exception ex) { Log.Warn("The cover's color could not be read", ex); }
        Known.AddOrUpdate(picture, c);
        return c;
    }

    static Color Read(BitmapSource picture)
    {
        const int n = 16;
        var small = new FormatConvertedBitmap(new TransformedBitmap(picture, new ScaleTransform((double)n / picture.PixelWidth, (double)n / picture.PixelHeight)), PixelFormats.Bgr32, null, 0);
        int w = small.PixelWidth, h = small.PixelHeight;
        var px = new byte[w * h * 4];
        small.CopyPixels(px, w * 4, 0);
        // Twelve hues. A pixel votes with how vivid it is; the hue with the most votes wins, and its mean is the color.
        var sums = new (double R, double G, double B, double All)[12];
        for (var i = 0; i < px.Length; i += 4)
        {
            double b = px[i], g = px[i + 1], r = px[i + 2], max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), chroma = max - min;
            if (chroma < 24 || max < 40) continue;
            var hue = max == r ? ((g - b) / chroma + 6) % 6 : max == g ? (b - r) / chroma + 2 : (r - g) / chroma + 4;
            var weight = chroma / 255 * (0.4 + 0.6 * max / 255);
            ref var s = ref sums[(int)(hue * 2) % 12];
            s = (s.R + r * weight, s.G + g * weight, s.B + b * weight, s.All + weight);
        }
        var best = sums.MaxBy(s => s.All);
        return best.All < n * n * 0.012 ? Plain : Color.FromRgb((byte)(best.R / best.All), (byte)(best.G / best.All), (byte)(best.B / best.All));
    }
}
