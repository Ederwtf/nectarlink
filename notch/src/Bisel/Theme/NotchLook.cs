using System.Numerics;
using System.Windows;
using System.Windows.Media;
using Bisel.Core;
using Bisel.Theme.Liquid;

namespace Bisel.Theme;

/// <summary>
/// The notch's colors. One look for black and dark glass alike, so nothing has to change while one becomes the other: fills are thin layers of white over
/// whatever the body is, never a second piece of glass. Text is computed, not chosen: each grade is as quiet as it can be and still reads 4.5:1 on the
/// brightest thing the glass lets through. <see cref="For"/> true is the counterpart for light glass. Every brush is frozen.
/// </summary>
internal static class NotchLook
{
    /// <summary>The opaque card, for what must not let the backdrop through (the Terminal, a color cut out of a card).</summary>
    public const string SolidCardKey = "SolidCardBrush";

    const double Card = 0.085, CardOver = 0.12, Control = 0.11, ControlOver = 0.17, ControlDown = 0.23;

    static ResourceDictionary? _dark, _light;
    static float _white = LiquidOptics.White(35);

    public static ResourceDictionary For(bool light) => light ? _light ??= Light() : _dark ??= Dark();

    /// <summary>The accent changed.</summary>
    internal static void Forget() => _dark = _light = null;

    /// <summary>How bright white gets behind the glass changed (the tint slider), or the notch has no glass at all (0).</summary>
    /// <returns>The colors are others now.</returns>
    internal static bool Behind(float white)
    {
        if (_white == white) return false;
        _white = white;
        Forget();
        return true;
    }

    /// <summary>The brightest a card gets on dark glass.</summary>
    internal static Color Brightest => Rgb(Vector3.Lerp(LiquidOptics.Dark(Vector3.One, Math.Max(_white, 0.02f), 0), Vector3.One, (float)Card));

    static ResourceDictionary Dark()
    {
        var under = Brightest;
        Brush Text(byte r, byte g, byte b) => ThemeManager.Frozen(Contrast.Lifted(Color.FromRgb(r, g, b), [under]));
        var look = new ResourceDictionary
        {
            [ThemeManager.LookKey] = false,
            [SolidCardKey] = Solid(Color.FromRgb(0x16, 0x16, 0x18)),
            ["SurfaceBrush"] = Solid(Colors.Black),
            ["SurfaceRaisedBrush"] = Solid(Color.FromRgb(0x26, 0x26, 0x29)), // menus, drop-downs and notices stay opaque
            ["WindowBrush"] = Solid(Color.FromRgb(0x1E, 0x1E, 0x20)),
            ["CardBrush"] = Solid(Colors.White, Card),
            ["CardHoverBrush"] = Solid(Colors.White, CardOver),
            ["RimBrush"] = Solid(Colors.White, 0.10),
            ["StrokeBrush"] = Solid(Colors.White, 0.08),
            ["StrokeStrongBrush"] = Solid(Colors.White, 0.24),
            ["GlintBrush"] = Glint(Colors.White, 0.20, 0.02, 0.09),
            ["ControlBrush"] = Solid(Colors.White, Control),
            ["ControlHoverBrush"] = Solid(Colors.White, ControlOver),
            ["ControlPressedBrush"] = Solid(Colors.White, ControlDown),
            ["SelectionBrush"] = Solid(Colors.White, Control),
            ["RaisedBrush"] = Solid(Colors.White, 0.26),
            ["TextPrimaryBrush"] = Solid(Colors.White),
            ["SelectedTextBrush"] = Solid(Colors.White),
            ["TextSecondaryBrush"] = Text(0xB4, 0xB4, 0xBA),
            ["TextTertiaryBrush"] = Text(0x96, 0x96, 0x9C),
            ["DangerBrush"] = Text(0xFF, 0x61, 0x59),
            ["SuccessBrush"] = Text(0x30, 0xD1, 0x58),
            ["WarningBrush"] = Text(0xFF, 0x9F, 0x0A),
            ["ScrollThumbBrush"] = Solid(Colors.White, 0.35),
        };
        foreach (var (key, brush) in ThemeManager.AccentBrushes(ThemeManager.Accent, under, dark: true)) look[key] = brush;
        return look;
    }

    static ResourceDictionary Light()
    {
        var under = Rgb(LiquidOptics.Lit(Vector3.Zero, LiquidOptics.LightBlack) * LiquidOptics.LightBottom);
        Brush Text(byte r, byte g, byte b) => ThemeManager.Frozen(Contrast.Lifted(Color.FromRgb(r, g, b), [under], light: true));
        var look = new ResourceDictionary
        {
            [ThemeManager.LookKey] = true,
            [SolidCardKey] = Solid(Color.FromRgb(0xFA, 0xFA, 0xFB)),
            ["SurfaceBrush"] = Solid(Colors.Black),
            ["SurfaceRaisedBrush"] = Solid(Color.FromRgb(0xF4, 0xF4, 0xF6)),
            ["WindowBrush"] = Solid(Color.FromRgb(0xF4, 0xF4, 0xF6)),
            ["CardBrush"] = Solid(Colors.White, 0.32),
            ["CardHoverBrush"] = Solid(Colors.White, 0.44),
            ["RimBrush"] = Solid(Colors.Black, 0.06),
            ["StrokeBrush"] = Solid(Colors.Black, 0.07),
            ["StrokeStrongBrush"] = Solid(Colors.Black, 0.22),
            ["GlintBrush"] = Glint(Colors.White, 0.70, 0.12, 0.35),
            ["ControlBrush"] = Solid(Colors.Black, 0.06),
            ["ControlHoverBrush"] = Solid(Colors.Black, 0.10),
            ["ControlPressedBrush"] = Solid(Colors.Black, 0.15),
            ["SelectionBrush"] = Solid(Colors.Black, 0.08),
            ["RaisedBrush"] = Solid(Colors.White, 0.85),
            ["TextPrimaryBrush"] = Solid(Color.FromRgb(0x0A, 0x0A, 0x0C)),
            ["SelectedTextBrush"] = Solid(Color.FromRgb(0x0A, 0x0A, 0x0C)),
            ["TextSecondaryBrush"] = Text(0x4A, 0x4A, 0x50),
            ["TextTertiaryBrush"] = Text(0x60, 0x60, 0x66),
            ["DangerBrush"] = Text(0xD7, 0x00, 0x15),
            ["SuccessBrush"] = Text(0x00, 0x80, 0x3C),
            ["WarningBrush"] = Text(0xB2, 0x50, 0x00),
            ["ScrollThumbBrush"] = Solid(Colors.Black, 0.35),
        };
        foreach (var (key, brush) in ThemeManager.AccentBrushes(ThemeManager.Accent, under, dark: false)) look[key] = brush;
        return look;
    }

    /// <summary>The opaque card where <paramref name="e"/> is: the look's own on the notch, the usual card in the app's windows.</summary>
    public static Brush SolidCard(FrameworkElement e) => (Brush)(e.TryFindResource(SolidCardKey) ?? e.FindResource("CardBrush"));

    /// <summary>Light that catches the upper edge of a raised part, and a little of the lower one.</summary>
    static LinearGradientBrush Glint(Color c, double top, double middle, double bottom)
    {
        Color A(double a) => Color.FromArgb((byte)Math.Round(255 * a), c.R, c.G, c.B);
        var b = new LinearGradientBrush([new(A(top), 0), new(A(middle), 0.45), new(A(bottom), 1)], new Point(0, 0), new Point(0, 1));
        b.Freeze();
        return b;
    }

    static Color Rgb(Vector3 c)
    {
        c = Vector3.Clamp(c, Vector3.Zero, Vector3.One) * 255;
        return Color.FromRgb((byte)MathF.Round(c.X), (byte)MathF.Round(c.Y), (byte)MathF.Round(c.Z));
    }

    static SolidColorBrush Solid(Color c, double alpha = 1) => ThemeManager.Frozen(Color.FromArgb((byte)Math.Round(255 * alpha), c.R, c.G, c.B));
}
