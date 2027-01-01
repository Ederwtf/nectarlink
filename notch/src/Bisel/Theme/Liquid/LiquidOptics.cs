using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;

namespace Bisel.Theme.Liquid;

/// <summary>How the liquid glass looks. Lengths are in DIPs. Settings and config.json (<see cref="GlassConfig"/>) change <see cref="Standard"/>.</summary>
internal sealed record LiquidLook
{
    public static readonly LiquidLook Standard = new();

    /// <summary>Dark glass: how bright white gets behind it (<see cref="LiquidOptics.White"/>).</summary>
    public double White { get; init; } = LiquidOptics.White(35);
    /// <summary>The glass may turn light over a light background. Off: it is always dark.</summary>
    public bool Adapts { get; init; }

    /// <summary>Index of refraction. 1 is air: nothing moves, which makes the blur-only control.</summary>
    public double Ior { get; init; } = 1.35;
    /// <summary>How strong the bend is, as a share of what the light's path gives.</summary>
    public double Refraction { get; init; } = 1;
    /// <summary>How deep the curved edge is: light bends from the outline to here and goes straight through further in.</summary>
    public double Depth { get; init; } = 30;
    /// <summary>The color split, as a share of the bend.</summary>
    public double Spread { get; init; } = 0.05;
    /// <summary>The blur in the body, as a Gaussian's sigma. The outline keeps the backdrop sharp, but for the antialiasing.</summary>
    public double Blur { get; init; } = 7;
    /// <summary>The light on the edges and the shadows, 0 to 1.</summary>
    public double Light { get; init; } = 1;
    /// <summary>The glass's tone (<see cref="LiquidOptics.Dark"/> or <see cref="LiquidOptics.Lit"/>), 0 to 1.</summary>
    public double Dim { get; init; } = 1;
    /// <summary>How much of the blur there is in the body, 0 to 1.</summary>
    public double Frost { get; init; } = 1;
    /// <summary>For a weak graphics chip: the copy behind the glass is half as wide and high, each pixel looks at it a third as often, and a busy display is
    /// followed at half the rate. The outline stays as sharp as it is.</summary>
    public bool Eco { get; init; }
    /// <summary>Display pixels per pixel of the copy, on each side.</summary>
    public int Coarse => Eco ? 2 : 1;
    public int Taps => Eco ? 4 : 12;
    /// <summary>The least time between two pictures of a busy display.</summary>
    public int FrameMs => Eco ? 33 : 15;

    /// <summary>The same glass without refraction.</summary>
    public LiquidLook BlurOnly => this with { Ior = 1, Spread = 0 };
    /// <summary>Only the lens: what the displacement is measured on.</summary>
    public LiquidLook LensOnly => this with { Spread = 0, Blur = 0.01, Light = 0, Dim = 0, Frost = 0 };
}

/// <summary>One primitive of the glass, in pixels of the window: exactly the notch's own rectangle and corners. <see cref="Rim"/> is how far from its outline the clear edge
/// takes to become the body, <see cref="Bend"/> the strength of its lens (<see cref="LiquidOptics.Reach"/> at full size). <see cref="Power"/> is how square its corners are
/// (2: circles), <see cref="Ear"/> the radius of the two concave ears it hangs from the window's upper edge by.</summary>
internal readonly record struct LiquidShape(Rect Box, double Radius, double Depth, double Rim, double Bend, double Power = 2, double Ear = 0)
{
    /// <summary>How far it reaches for the pieces before it: closer than that they lean toward each other and join. 0: it stays on its own.</summary>
    public double Join { get; init; }
    /// <summary>0: a piece of the sheet. More: a card on it, raised that much (at most 1).</summary>
    public double Raised { get; init; }
}

/// <summary>The primitives of one picture, the notch first. Two lists with the same pieces are equal, so a frame that changes nothing is never drawn.</summary>
internal sealed class LiquidPieces(params LiquidShape[] all) : IEquatable<LiquidPieces>
{
    /// <summary>As many as the shader's constants have places for.</summary>
    public const int Most = 8;

    public ReadOnlySpan<LiquidShape> All => all.AsSpan(0, Math.Min(all.Length, Most));
    public LiquidShape Notch => all[0];

    public bool Equals(LiquidPieces? other) => other is not null && All.SequenceEqual(other.All);
    public override bool Equals(object? obj) => Equals(obj as LiquidPieces);
    public override int GetHashCode()
    {
        var h = new HashCode();
        foreach (var s in All) h.Add(s);
        return h.ToHashCode();
    }
}

/// <summary>What is drawn: the window's place on the display and the glass in it.</summary>
/// <param name="Left">The window's corner relative to the display's, in pixels, like <paramref name="Top"/>.</param>
internal sealed record LiquidFrame(int Left, int Top, int Width, int Height, double Scale, LiquidPieces Pieces)
{
    /// <summary>The part whose background decides between light and dark glass, in pixels of the window; null: the surface itself. While the notch opens it is the whole
    /// panel from the first moment, so the glass turns once and not on the way.</summary>
    public Rect? Judged { get; init; }

    public LiquidLook Look { get; init; } = LiquidLook.Standard;

    /// <summary><see cref="Judged"/> as far as the window goes.</summary>
    public Rect Judge() => Rect.Intersect(Judged ?? Pieces.Notch.Box, new Rect(0, 0, Width, Height));

    /// <summary>Every pixel the glass and its shadow can touch.</summary>
    public Area Region()
    {
        var all = Pieces.Notch.Box;
        foreach (var s in Pieces.All) if (s.Raised == 0) all.Union(s.Box);
        all.Inflate(10 * Scale, 10 * Scale);
        return new Area((int)Math.Floor(all.Left), (int)Math.Floor(all.Top), (int)Math.Ceiling(all.Right), (int)Math.Ceiling(all.Bottom)).Clip(Width, Height);
    }

    /// <summary>Every pixel the glass can show something of, in the window: <see cref="Region"/> and what the blur reads past it.</summary>
    public Area Sampled(LiquidLook look) => Region().Grow((int)Math.Ceiling(look.Blur * 3 * Scale) + 4).Clip(LiquidRenderer.Whole(Width), LiquidRenderer.Whole(Height));

    /// <summary><see cref="Sampled"/> on a display of that size. Past the display's edge the glass goes on with the edge's own pixels, so they count too.</summary>
    public Area Watched(LiquidLook look, int width, int height)
    {
        var a = Sampled(look);
        return new(Math.Clamp(a.Left + Left, 0, width - 1), Math.Clamp(a.Top + Top, 0, height - 1), Math.Clamp(a.Right + Left - 1, 0, width - 1) + 1, Math.Clamp(a.Bottom + Top - 1, 0, height - 1) + 1);
    }
}

/// <summary>The numbers of the liquid glass, shared by the shader's constants, the notch window and the checks.</summary>
internal static class LiquidOptics
{
    /// <summary>The bend at the lens's outline is this many DIPs times the tangent of the light's turn (50 * sqrt(2), from the lens this one is adapted from).</summary>
    public const double Reach = 70.7106781;

    /// <summary>The place a backdrop pixel seen <paramref name="inside"/> DIPs from the outline comes from, in DIPs further toward the middle.</summary>
    /// <param name="strength">Less than <see cref="Reach"/> for a shape without room for the whole bend.</param>
    public static double Bend(double inside, double depth, double ior, double strength = Reach)
    {
        var x = Math.Clamp(1 - inside / depth, 0, 1);
        x *= x;
        return strength * Math.Tan(Math.Asin(x) - Math.Asin(x / ior));
    }

    /// <summary>The strength at which the outline shows the backdrop from at most <paramref name="reach"/> DIPs inside. It keeps a small shape from looking past its
    /// far side and leaves the bend its gradual fall.</summary>
    public static double Strength(double reach, double ior) => ior <= 1 ? Reach : Math.Min(Reach, reach / Turn(ior));

    /// <summary>The glass of a notch surface: its own outline, with the lens inside it.</summary>
    /// <param name="contour">The surface in the window, in DIPs. Where it hangs from the display's edge the glass has no edge.</param>
    /// <param name="join">How far it reaches for the pieces before it, in DIPs.</param>
    public static LiquidShape Shape(Contour contour, double scale, LiquidLook look, double join = 0)
    {
        var (surface, radius, open) = (contour.Box, contour.Reach, contour.Hangs);
        // A lens only as deep as the shape has room for, and no stronger than keeps its light inside the shape.
        var room = open ? surface.Height * 0.62 : surface.Height / 2;
        var depth = Math.Clamp(room, 0.5, look.Depth);
        // Clear at the outline, the body from where content may begin.
        var grown = Math.Clamp((surface.Height - Shell.NotchWindow.PillH) / 120, 0, 1);
        var rim = Math.Min(open || grown > 0 ? 7 + 5 * grown : 5, surface.Height * 0.27);
        var box = surface;
        if (open) // far enough up that the top has neither an edge nor a lens
        {
            var up = look.Depth + radius + 8;
            box = new Rect(box.X, surface.Top - up, box.Width, surface.Height + up);
        }
        box.Scale(scale, scale);
        return new(box, radius * scale, depth * scale, rim * scale, Strength(room, look.Ior) * look.Refraction * scale, contour.Power, contour.Ear * scale) { Join = join * scale };
    }

    /// <summary>Raised by less than this, a card does not show.</summary>
    public const double Flat = 1 / 512.0;

    /// <summary>A card on the panel, in DIPs of the window: a small lens of its own along its edge, in the same sheet of glass.</summary>
    /// <param name="raised">How far it stands out, 0 to 1. Flat is still a card: with a 0 the shader would take it for one more piece of the sheet.</param>
    public static LiquidShape Card(Rect box, double radius, double raised, double scale, LiquidLook look)
    {
        var depth = Math.Max(0.5, Math.Min(10, Math.Min(box.Width, box.Height) / 2));
        box.Scale(scale, scale);
        return new(box, radius * scale, depth * scale, 1, Strength(depth, look.Ior) * look.Refraction * scale) { Raised = Math.Clamp(raised, Flat, 1) };
    }

    /// <summary>The tangent of the light's turn at the outline: with the strength of a lens it gives the longest way the edge looks.</summary>
    public static double Turn(double ior) => ior <= 1 ? 0 : Math.Tan(Math.PI / 2 - Math.Asin(1 / ior));

    // ---------- readable by construction ----------

    /// <summary>Dark glass, for white text: how bright white gets behind it. Light glass, for dark text: how dark black gets.</summary>
    public const float DarkWhite = 0.365f, LightBlack = 0.61f;
    /// <summary>The same for the tint slider: 0 is the clearest dark glass white text reads on, 100 almost black.</summary>
    public static float White(int tint) => DarkWhite + (0.13f - DarkWhite) * Math.Clamp(tint, 0, 100) / 100f;
    /// <summary>Dark glass's own light, at its top and at its bottom: it shows over black.</summary>
    public const float GlowTop = 0.10f, GlowBottom = 0.05f;
    /// <summary>Both are lit from above: the share of their brightness at their top and at their bottom.</summary>
    public const float DarkTop = 1, DarkBottom = 0.88f, LightTop = 0.99f, LightBottom = 0.955f;

    /// <summary>The glass is light where what is behind it is at least this bright on average, and stays as it is that close to it.</summary>
    public const float LightFrom = 0.48f, Steady = 0.05f;

    static readonly Vector3 Luma = new(0.2126f, 0.7152f, 0.0722f);

    static Vector3 Pow(Vector3 c, float by) => new(MathF.Pow(c.X, by), MathF.Pow(c.Y, by), MathF.Pow(c.Z, by));

    /// <summary>The shader's Brightness, for a color as the display encodes it (0 to 1).</summary>
    public static float Brightness(Vector3 c) => MathF.Pow(MathF.Max(Vector3.Dot(Pow(c, 2.2f), Luma), 1e-9f), 1 / 2.2f);

    static float Bounded(float v, float most) => v / MathF.Pow(1 + MathF.Pow(v, 4) * (1 / MathF.Pow(most, 4) - 1), 0.25f);

    /// <summary>The shader's dark glass: what is behind keeps its hue, white ends at <paramref name="white"/>, and <paramref name="glow"/> is its own light.</summary>
    public static Vector3 Dark(Vector3 c, float white, float glow)
    {
        float l = Brightness(c), f = Bounded(l, white);
        return c * (f / MathF.Max(l, 1e-4f)) + new Vector3(glow * (1 - f / white));
    }

    /// <summary>The shader's Lit: what is behind gets brighter in its own hue, then white light does the rest, and black ends at <paramref name="black"/>.</summary>
    public static Vector3 Lit(Vector3 c, float black)
    {
        var light = Pow(c, 2.2f);
        float f = 1 - Bounded(1 - Brightness(c), 1 - black), to = MathF.Pow(f, 2.2f), from = Vector3.Dot(light, Luma);
        var gain = Math.Clamp(MathF.Min(to / MathF.Max(from, 1e-4f), 1 / MathF.Max(MathF.Max(light.X, MathF.Max(light.Y, light.Z)), 1e-4f)), 1, 10);
        return Pow(Vector3.Lerp(light * gain, Vector3.One, Math.Clamp((to - from * gain) / MathF.Max(1 - from * gain, 1e-4f), 0, 1)), 1 / 2.2f);
    }

    /// <summary>WCAG relative luminance.</summary>
    public static double Luminance(Vector3 c)
    {
        static double Lin(double v) => v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        return 0.2126 * Lin(c.X) + 0.7152 * Lin(c.Y) + 0.0722 * Lin(c.Z);
    }
}

/// <summary>The shader's constants, in its layout.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct LiquidConstants
{
    public Vector2 Origin, SourceSize, Size;
    public float Dpr, White;
    public Vector2 Step;
    public float Sigma, Shade;
    public float Spread, Light, Dim, Frost;
    public Vector4 Tone, Fall, Judged, Limit, Scene, Copied;
    public Places Box, Form, Lens;

    [InlineArray(LiquidPieces.Most)] public struct Places { Vector4 _first; }
}
