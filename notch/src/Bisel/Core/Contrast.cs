using System.Windows.Media;
using Bisel.Theme;

namespace Bisel.Core;

/// <summary>WCAG contrast of opaque sRGB colors.</summary>
internal static class Contrast
{
    /// <summary>The least for text.</summary>
    public const double Text = 4.5;

    static readonly double[] Linear = [.. Enumerable.Range(0, 256).Select(v => v / 255.0).Select(x => x <= 0.04045 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4))];

    public static double Luminance(Color c) => 0.2126 * Linear[c.R] + 0.7152 * Linear[c.G] + 0.0722 * Linear[c.B];

    public static double Ratio(Color a, Color b)
    {
        double la = Luminance(a), lb = Luminance(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    /// <summary>A color the app did not choose, on one that may not be the app's either: mixed toward black or white, whichever stands out more there.</summary>
    public static Color Readable(Color c, Color behind) => Lifted(c, [behind], Ratio(Colors.Black, behind) >= Ratio(Colors.White, behind));

    /// <summary>Mix toward the high-contrast ink in steps of 0.05 until the color reaches 4.5:1 on every surface.</summary>
    public static Color Lifted(Color c, IReadOnlyList<Color> surfaces, bool light = false)
    {
        var ink = light ? Colors.Black : Colors.White;
        for (var step = 0; step < 20; step++)
        {
            var lifted = step == 0 ? c : ThemeManager.Mix(c, ink, step * 0.05);
            if (surfaces.All(s => Ratio(lifted, s) >= Text)) return lifted;
        }
        return ink;
    }
}
