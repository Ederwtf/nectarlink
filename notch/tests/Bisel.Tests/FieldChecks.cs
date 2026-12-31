using System.Windows;
using System.Windows.Media;
using Bisel.Theme;
using Bisel.Theme.Liquid;

namespace Bisel.Tests;

/// <summary>The geometry, without a graphics card.</summary>
static class FieldChecks
{
    static readonly Contour A = new(new Rect(0, 100, 100, 40), 20, 0), B = new(new Rect(110, 105, 30, 30), 15, 0);

    [Check("shapes apart by more than they reach stay as they are")]
    static void Apart()
    {
        for (double x = -10; x < 150; x += 1.7)
            for (double y = 90; y < 150; y += 1.3)
            {
                var (a, b) = (LiquidField.At(new(x, y), A), LiquidField.At(new(x, y), B));
                var both = LiquidField.Union(a, b, 10).Inside;
                if (Math.Max(a.Inside, b.Inside) > 0) Expect.That(both > 0, "inside one is inside both");
                else if (Math.Max(a.Inside, b.Inside) < -2.5) Expect.That(both < 0, $"something grew at {x:0},{y:0}");
            }
        Expect.That(LiquidField.Neck(A, B, 10) is null, "a neck over the gap at rest");
    }

    [Check("closer than that they are one sheet")]
    static void Joined()
    {
        var middle = new Point(105, 120);
        Expect.That(LiquidField.At(middle, A).Inside < 0 && LiquidField.At(middle, B).Inside < 0, "the gap is empty");
        Expect.That(LiquidField.Union(LiquidField.At(middle, A), LiquidField.At(middle, B), 30).Inside > 0, "nothing bridges the gap");
        Expect.That(LiquidField.Neck(A, B, 30) is { } neck && neck.FillContains(middle), "the black notch has no neck");
    }

    [Check("the normal is the way the distance grows, also in the neck")]
    static void Normals()
    {
        const double e = 0.01;
        LiquidField.Hit At(double x, double y) => LiquidField.Union(LiquidField.At(new(x, y), A), LiquidField.At(new(x, y), B), 24);
        var random = new Random(7);
        for (var i = 0; i < 4000; i++)
        {
            double x = random.NextDouble() * 160 - 10, y = random.NextDouble() * 60 + 90;
            if (LiquidField.At(new(x, y), A).Inside > 17 || Math.Max(At(x, y).Inside, -8) == -8) continue; // the middle line, and far outside
            var slope = new Vector(At(x + e, y).Inside - At(x - e, y).Inside, At(x, y + e).Inside - At(x, y - e).Inside) / (2 * e);
            var normal = At(x, y).Normal;
            if (slope.Length < 0.3 || normal.Length < 0.3) continue; // where the two pull against each other there is none
            slope.Normalize(); normal.Normalize();
            Expect.That(-(slope * normal) > 0.90, $"{x:0.0},{y:0.0}: {normal} against {-slope}");
        }
    }

    [Check("the outline WPF draws is where the field is zero")]
    static void Outline()
    {
        foreach (var c in new[] { A, B, new Contour(new Rect(30, 0, 720, 380), 36, 14), new Contour(new Rect(290, 0, 200, 36), 14, 7), new Contour(new Rect(290, 6, 200, 36), 18, 0) })
        {
            var g = c.Build().GetFlattenedPathGeometry(0.02, ToleranceType.Absolute);
            foreach (var f in g.Figures)
                foreach (var p in f.Segments.OfType<PolyLineSegment>().SelectMany(s => s.Points).Where(p => !c.Hangs || p.Y > 0.5))
                    Expect.Near(0, LiquidField.At(p, c).Inside, 0.2, $"{c.Box} at {p}");
        }
    }

    [Check("two equal scenes are one, and any change is another")]
    static void Equality()
    {
        LiquidFrame F(double x) => Scenes.Collapsed(LiquidLook.Standard, x);
        Expect.That(F(0.5) == F(0.5) && F(0.5).GetHashCode() == F(0.5).GetHashCode(), "the same scene twice");
        Expect.That(F(0.5) != F(0.51) && F(0.5) != F(0.5) with { Look = LiquidLook.Standard with { Eco = true } }, "a change was missed");
        Expect.That(Scenes.Open(LiquidLook.Standard, 1) != Scenes.Open(LiquidLook.Standard, 0.35), "the phone went offline and nothing was drawn");
    }
}
