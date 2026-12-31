using System.Windows;
using System.Windows.Media;

namespace Bisel.Theme.Liquid;

/// <summary>
/// The distance field of the shader, for the processor: what the black notch needs to flow into its drop the way the glass does, and what the checks measure the
/// shader against. The same names and the same steps as in LiquidGlass.hlsl, part 1.
/// </summary>
internal static class LiquidField
{
    /// <summary>How far inside the outline a place is (negative: outside), and which way is out.</summary>
    public readonly record struct Hit(double Inside, Vector Normal);

    public static Hit At(Point p, in Contour c)
    {
        var b = c.Box;
        double x = p.X - (b.Left + b.Width / 2), y = p.Y - (b.Top + b.Height / 2), halfW = b.Width / 2, halfH = b.Height / 2;
        if (c.Hangs) // no edge on top: the box goes on upward, as in LiquidOptics.Shape
        {
            var up = 60 + c.Reach;
            (y, halfH) = (y + up / 2, halfH + up / 2);
        }
        var hit = Rounded(x, y, halfW, halfH, c.Reach, c.Power);
        var fromTop = p.Y - b.Top;
        if (!c.Hangs || fromTop >= c.Ear) return hit;
        double side = x < 0 ? -1 : 1, vx = x * side - halfW - c.Ear, vy = fromTop - c.Ear, far = Math.Max(Math.Sqrt(vx * vx + vy * vy), 1e-3);
        var inside = vx < 0 ? far - c.Ear : -Math.Sqrt(vx * vx + fromTop * fromTop);
        return inside > b.Bottom - p.Y ? hit : new(inside, vx < 0 ? new Vector(-vx * side, -vy) / far : new Vector(side, 0));
    }

    static Hit Rounded(double x, double y, double halfW, double halfH, double radius, double power)
    {
        var r = Math.Min(radius, Math.Min(halfW, halfH));
        double cx = Math.Abs(x) - halfW + r, cy = Math.Abs(y) - halfH + r, sx = x < 0 ? -1 : 1, sy = y < 0 ? -1 : 1;
        if (cx > 0 && cy > 0)
        {
            var far = Math.Pow(Math.Pow(cx / r, power) + Math.Pow(cy / r, power), 1 / power);
            var slope = new Vector(Math.Pow(Math.Max(cx / (r * far), 1e-4), power - 1), Math.Pow(Math.Max(cy / (r * far), 1e-4), power - 1));
            var inside = r * (1 - far) / slope.Length;
            slope.Normalize();
            return new(inside, new(slope.X * sx, slope.Y * sy));
        }
        return new(r - Math.Max(Math.Max(cx, cy), 0) - Math.Min(Math.Max(cx, cy), 0), cx > cy ? new(sx, 0) : new(0, sy));
    }

    /// <summary>The smooth union: apart by more than <paramref name="reach"/> two shapes do not know of each other, closer they lean toward each other and join.</summary>
    public static Hit Union(Hit a, Hit b, double reach)
    {
        double ahead = a.Inside - b.Inside, h = Math.Clamp(1 - Math.Abs(ahead) / Math.Max(reach, 1e-3), 0, 1), share = ahead >= 0 ? h / 2 : 1 - h / 2;
        return new(Math.Max(a.Inside, b.Inside) + h * h * reach / 4, a.Normal * (1 - share) + b.Normal * share);
    }

    /// <summary>What the smooth union adds between a shape and a drop to the right of it, or null while nothing joins them. Drawn counterclockwise, as the shapes are.</summary>
    public static Geometry? Neck(Contour shape, Contour drop, double reach)
    {
        double y = drop.Box.Top + drop.Box.Height / 2, from = shape.Box.Right - 6, to = drop.Box.Left + 6;
        if (reach <= 0 || to <= from || drop.Box.Right <= shape.Box.Right) return null;
        double In(double px, double py) => Union(At(new(px, py), shape), At(new(px, py), drop), reach).Inside;
        var steps = Math.Clamp((int)Math.Ceiling(to - from), 6, 40);
        var (upper, lower) = (new Point[steps + 1], new Point[steps + 1]);
        for (var i = 0; i <= steps; i++)
        {
            var x = from + (to - from) * i / steps;
            if (In(x, y) <= 0) return null; // apart
            upper[steps - i] = new(x, Math.Max(shape.Hangs ? shape.Box.Top : double.MinValue, Edge(-1)));
            lower[i] = new(x, Edge(1));

            double Edge(int way)
            {
                double inside = 0, outside = 2;
                while (outside < 60 && In(x, y + way * outside) > 0) (inside, outside) = (outside, outside + 2);
                for (var n = 0; n < 9; n++) { var m = (inside + outside) / 2; if (In(x, y + way * m) > 0) inside = m; else outside = m; }
                return y + way * inside;
            }
        }
        var g = new StreamGeometry { FillRule = FillRule.Nonzero };
        using (var c = g.Open())
        {
            c.BeginFigure(upper[^1], true, true);
            c.PolyLineTo(lower, true, true);
            c.PolyLineTo(upper, true, true);
        }
        g.Freeze();
        return g;
    }
}
