using System.Diagnostics;
using System.Numerics;
using System.Windows;
using Bisel.Theme;
using Bisel.Theme.Liquid;

namespace Bisel.Tests;

/// <summary>The shader itself, on Direct3D.</summary>
static unsafe class ShaderChecks
{
    static readonly LiquidLook Look = LiquidLook.Standard;

    static double Contrast(double a, double b) => (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);

    [Check("the pixels it covers are the field's, with and without a neck")]
    static void Cover()
    {
        using var g = new Glass();
        g.Show(Scenes.W, Scenes.H, Scenes.Desk);
        foreach (var at in new double?[] { null, 0.2, 0.5, 0.7, 1 })
        {
            var (pill, drop, join) = Scenes.Pill(at);
            var picture = g.Draw(Scenes.Collapsed(Look, at));
            for (var y = 0; y < 44; y++)
                for (var x = 270; x < 540; x++)
                {
                    var hit = LiquidField.At(new(x + 0.5, y + 0.5), pill);
                    if (drop is { } d) hit = LiquidField.Union(hit, LiquidField.At(new(x + 0.5, y + 0.5), d), join);
                    if (hit.Normal.Length < 0.4) continue;
                    var inside = hit.Inside / hit.Normal.Length;
                    if (inside > 0.8) Expect.Near(1, picture[x, y].Alpha, 0.01, $"drop {at}, inside at {x},{y}");
                    if (inside < -0.8) Expect.That(picture[x, y].Alpha < 0.3, $"drop {at}: glass outside at {x},{y}");
                }
            picture.Save($"drop-{at?.ToString("0.0") ?? "none"}", Scenes.Desk);
        }
    }

    [Check("while the notch opens and closes, a card draws nothing outside it")]
    static void CardInside()
    {
        using var g = new Glass();
        g.Show(Scenes.W, Scenes.H, Scenes.Desk);
        foreach (var at in new[] { 0, 0.1, 0.25, 0.5, 0.75, 0.9, 1 })
        {
            // The card has its place from the first frame on, and rises with the panel's content, which comes last.
            var shape = LiquidOptics.Shape(Scenes.Opening(at), 1, Look);
            var (alone, both) = (g.Draw(Scenes.Frame(Look, 1, shape)), g.Draw(Scenes.Frame(Look, 1, shape, LiquidOptics.Card(Scenes.Card, 24, Math.Clamp((at - 0.55) / 0.4, 0, 1), 1, Look))));
            both.Save($"opening-{at:0.00}", Scenes.Desk);
            for (var y = 0; y < Scenes.H; y++)
                for (var x = 0; x < Scenes.W; x++)
                    Expect.Near(alone[x, y].Alpha, both[x, y].Alpha, 0.001, $"open by {at}: a card at {x},{y}");
        }
    }

    [Check("white text on dark glass and dark text on light glass read 4.5:1 over anything")]
    static void Readable()
    {
        using var g = new Glass();
        var random = new Random(3);
        var noise = new byte[Scenes.W * Scenes.H];
        random.NextBytes(noise);
        (string, Func<int, int, Vector3>)[] behind = [("white", (_, _) => Vector3.One), ("black", (_, _) => Vector3.Zero), ("noise", (x, y) => new(noise[y * Scenes.W + x] > 127 ? 1 : 0)), ("desk", Scenes.Desk),
            ("yellow", (_, _) => new(1, 1, 0)), ("blue and yellow", (x, _) => x / 60 % 2 == 0 ? new(0, 0, 1) : new(1, 1, 0))];
        foreach (var (name, color) in behind)
        {
            g.Show(Scenes.W, Scenes.H, color);
            foreach (var config in new[] { GlassConfig.Standard with { Tint = 0 }, new() { Tint = 0, Blur = 0, Refraction = 1.5, ColorSplit = 0.3, Edge = 60 }, new() { Tint = 0, Eco = true } })
                foreach (var shade in new[] { 0f, 1f })
                {
                    var p = g.Draw(Scenes.Open(config.Look(0, false, false)), shade);
                    for (var y = 14; y < 366; y += 3)
                        for (var x = 46; x < 734; x += 3)
                        {
                        // the raised card's lip is a line of light, no place for text
                            var card = Scenes.Card; card.Inflate(3, 3); var well = Scenes.Card; well.Inflate(-3, -3);
                            if (card.Contains(x, y) && !well.Contains(x, y)) continue;
                            var ratio = Contrast(LiquidOptics.Luminance(p[x, y].Color), shade == 0 ? 1 : LiquidOptics.Luminance(new(0x0A / 255f, 0x0A / 255f, 0x0C / 255f)));
                            Expect.That(ratio >= 4.5, $"{(shade == 0 ? "dark" : "light")} glass over {name}: {ratio:0.00}:1 at {x},{y}");
                        }
                }
        }
    }

    [Check("the bend is Snell's law, and refraction 0 leaves the picture where it is")]
    static void Bend()
    {
        using var g = new Glass();
        // The place of each pixel is its color: what the glass shows says where it looked.
        g.Show(Scenes.W, Scenes.H, (x, y) => new(x / 1024f, y / 512f, 0));
        var lens = Look.LensOnly;
        var shape = LiquidOptics.Shape(Scenes.Panel, 1, lens);
        var p = g.Draw(Scenes.Frame(lens, 1, shape));
        for (var x = 32; x < 90; x += 4) // the left side, halfway down: the normal points left
        {
            var inside = x + 0.5 - 30;
            Expect.Near(x + LiquidOptics.Bend(inside, lens.Depth, lens.Ior), p[x, 180].Color.X * 1024, 6, $"{inside} inside");
        }
        var flat = lens with { Refraction = 0 };
        p = g.Draw(Scenes.Frame(flat, 1, LiquidOptics.Shape(Scenes.Panel, 1, flat)));
        for (var x = 34; x < 90; x += 4) Expect.Near(x, p[x, 180].Color.X * 1024, 4, "without refraction");
    }

    [Check("the colors part along the bend, blue furthest")]
    static void Dispersion()
    {
        using var g = new Glass();
        g.Show(Scenes.W, Scenes.H, (x, _) => new(x / 1024f));
        double Part(double split)
        {
            var look = Look.LensOnly with { Spread = split };
            var c = g.Draw(Scenes.Frame(look, 1, LiquidOptics.Shape(Scenes.Panel, 1, look)))[36, 180].Color;
            return (c.Z - c.X) * 1024;
        }
        Expect.Near(0, Part(0), 1.1, "no split");
        Expect.That(Part(0.2) > 3, $"a split of 0.2 shows as {Part(0.2):0.0} px");
    }

    [Check("eco looks the same from a step back, and covers the same pixels")]
    static void Eco()
    {
        using var g = new Glass();
        g.Show(Scenes.W, Scenes.H, Scenes.Desk);
        var (full, eco) = (g.Draw(Scenes.Open(Look)), g.Draw(Scenes.Open(Look with { Eco = true })));
        double sum = 0; var count = 0;
        for (var y = 0; y < Scenes.H; y++)
            for (var x = 0; x < Scenes.W; x++)
            {
                Expect.Near(full[x, y].Alpha, eco[x, y].Alpha, 0.005, $"cover at {x},{y}");
                if (full[x, y].Alpha < 1) continue;
                sum += Vector3.Abs(full[x, y].Color - eco[x, y].Color).Length();
                count++;
            }
        Expect.That(sum / count < 0.02, $"{sum / count:0.000} apart on average");
        full.Save("open", Scenes.Desk);
        eco.Save("open-eco", Scenes.Desk);
        g.Draw(Scenes.Open(Look, 0)).Save("open-flat", Scenes.Desk);
        g.Draw(Scenes.Open(Look), 1).Save("open-light", Scenes.Desk);
        g.Draw(Scenes.Open(Look with { White = LiquidOptics.White(0), Spread = 0.2 })).Save("open-prism", Scenes.Desk);
        g.Draw(Scenes.Collapsed(Look, 0.6, 1, island: true)).Save("island-drop", Scenes.Desk);
    }

    [Check("what is behind the glass is compared, what is not is no change")]
    static void Compared()
    {
        using var g = new Glass();
        foreach (var eco in new[] { false, true })
        {
            var frame = Scenes.Collapsed(Look with { Eco = eco }, null);
            g.Show(Scenes.W, Scenes.H, Scenes.Desk);
            g.Draw(frame);
            bool Changed() => g.Renderer.Changed(frame, frame.Look, g.Display.View, g.Display.Width, g.Display.Height, 0);
            Expect.That(!Changed(), "the same picture");
            g.Show(Scenes.W, Scenes.H, (x, y) => y > 300 ? Vector3.Zero : Scenes.Desk(x, y));
            Expect.That(!Changed(), "something far under the pill");
            g.Show(Scenes.W, Scenes.H, (x, y) => x is > 380 and < 384 && y is > 10 and < 14 ? Vector3.One : Scenes.Desk(x, y));
            Expect.That(Changed(), "a mark right behind it");
        }
    }

    [Check("a hundred reloads leave nothing behind")]
    static void Reloads()
    {
        using var g = new Glass();
        g.Show(Scenes.W, Scenes.H, Scenes.Desk);
        var frame = Scenes.Open(Look);
        try
        {
            void Once(int i)
            {
                Expect.That(LiquidCode.Use(LiquidCode.Source + $"\n// {i}\n") is null, "the shader itself");
                Expect.That(g.Renderer.Refresh(), "the renderer did not take it");
                using var texture = g.D3D.CreateTexture(frame.Width, frame.Height, Direct3D.Bgra8);
                using var target = g.D3D.CreateTarget(texture);
                g.Renderer.Draw(frame, frame.Look, g.Display.View, g.Display.Width, g.Display.Height, 0, 0, target);
            }
            for (var i = 0; i < 5; i++) Once(i);
            long Memory() { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); using var me = Process.GetCurrentProcess(); return Math.Max(me.PrivateMemorySize64, me.WorkingSet64) >> 10; }
            var (holders, before) = (g.Holders(), Memory());
            for (var i = 5; i < 105; i++) Once(i);
            Expect.Same(holders, g.Holders(), "objects on the device");
            var grown = Memory() - before;
            Console.WriteLine($"      {holders} objects before and after, {before} KB of memory before, {grown} KB more after");
            // Wine draws with a Direct3D of its own, which keeps about 0.3 MB for every shader it has drawn with, also when all of them are the same and long released.
            if (!WindowChecks.OnWine) Expect.That(grown < 8 * 1024, $"{grown} KB more after 100 reloads");
        }
        finally { LiquidCode.Use(null); }
    }

    [Check("a shader with a mistake changes nothing, and says where it is")]
    static void Mistake()
    {
        var before = LiquidCode.Current.Version;
        var wrong = LiquidCode.Use(LiquidCode.Source.Replace("float down = ", "float down == "));
        Expect.That(wrong is { Length: > 10 } && wrong.Contains("error"), $"no word about it: {wrong}");
        Expect.Same(before, LiquidCode.Current.Version, "the version");
    }
}
