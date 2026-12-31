using System.Windows;
using System.Windows.Media;

namespace Bisel.Theme;

/// <summary>
/// The notch's outline, the same in WPF and in the glass's shader. Its corners are continuous: a superellipse that starts bending earlier than a circle of the
/// same size, as the corners of a screen do. A shape that hangs from the screen's edge flows into it through two concave ears.
/// </summary>
/// <param name="Box">The body, without the ears. DIPs of the window.</param>
/// <param name="Radius">The radius a circle would have. <see cref="Reach"/> is how far the corner really goes.</param>
/// <param name="Ear">The ears' radius. 0: the shape is closed and round on top too.</param>
public readonly record struct Contour(Rect Box, double Radius, double Ear)
{
    /// <summary>How square a full continuous corner is: 2 is a circle.</summary>
    const double Squarest = 2.6, Longer = 0.25;
    const int Steps = 14;

    public bool Hangs => Ear > 0;

    /// <summary>1: there is room for the whole continuous corner. 0: the ends are half circles already (a capsule), and those stay circles.</summary>
    double Room => Radius <= 0 ? 0 : Math.Clamp((Math.Min(Box.Width / 2, Hangs ? Box.Height - Ear : Box.Height / 2) / Radius - 1) / Longer, 0, 1);
    public double Reach => Radius * (1 + Longer * Room);
    public double Power => 2 + (Squarest - 2) * Room;

    /// <summary>The outline as a frozen geometry, moved by <paramref name="by"/> and made smaller by <paramref name="inset"/> on every side.</summary>
    public StreamGeometry Build(Vector by = default, double inset = 0, bool ears = true)
    {
        var g = new StreamGeometry();
        var b = Rect.Offset(Box, by);
        double l = b.Left + inset, r = Math.Max(l, b.Right - inset), t = b.Top + (Hangs ? 0 : inset), d = Math.Max(t, b.Bottom - inset);
        double reach = Math.Max(0, Math.Min(Reach - inset, Math.Min((r - l) / 2, d - t))), power = Power, ear = ears && Hangs ? Ear + inset : 0;
        using (var c = g.Open())
        {
            if (Hangs)
            {
                c.BeginFigure(new(l - ear, t), true, true);
                if (ear > 0) c.ArcTo(new(l, t + ear), new(ear, ear), 0, false, SweepDirection.Clockwise, true, false);
            }
            else
            {
                c.BeginFigure(new(l + reach, t), true, true);
                c.PolyLineTo(Corner(l + reach, t + reach, reach, power, 270, -1), true, true);
            }
            c.PolyLineTo(Corner(l + reach, d - reach, reach, power, 180, -1), true, true);
            c.PolyLineTo(Corner(r - reach, d - reach, reach, power, 90, -1), true, true);
            if (Hangs)
            {
                c.LineTo(new(r, t + ear), true, true);
                if (ear > 0) c.ArcTo(new(r + ear, t), new(ear, ear), 0, false, SweepDirection.Clockwise, true, false);
            }
            else c.PolyLineTo(Corner(r - reach, t + reach, reach, power, 0, -1), true, true);
        }
        g.Freeze();
        return g;
    }

    /// <summary>A quarter from <paramref name="from"/> degrees (0: right, 90: down) counterclockwise on the screen.</summary>
    static Point[] Corner(double x, double y, double reach, double power, double from, int turn)
    {
        var all = new Point[Steps + 1];
        for (var i = 0; i <= Steps; i++)
        {
            var a = (from + turn * 90.0 * i / Steps) * Math.PI / 180;
            double cos = Math.Cos(a), sin = Math.Sin(a);
            // The point of |x|^p + |y|^p = 1 in this direction.
            var far = Math.Pow(Math.Pow(Math.Abs(cos), power) + Math.Pow(Math.Abs(sin), power), -1 / power);
            all[i] = new(x + reach * far * cos, y + reach * far * sin);
        }
        return all;
    }
}
