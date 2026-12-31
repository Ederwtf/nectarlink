using System.Windows;
using System.Windows.Media;
using Bisel.Theme;

namespace Bisel.Shell;

/// <summary>
/// What the notch is painted with where there is no glass, and what covers the glass until it shows: ink, black as the edge of the screen. It draws straight into
/// a visual, so a frame of an animation costs one outline and no layout. It takes no input: the surface above it does.
/// </summary>
internal sealed class NotchBody : FrameworkElement
{
    /// <summary>Too little to see, but there for the pointer: clear pixels of a layered window let clicks through.</summary>
    const double Unseen = 2 / 255.0;

    readonly DrawingVisual _visual = new();
    Contour _contour;
    Contour? _drop;
    double _ink = 1, _rim;
    (Contour, Contour?, double, double, bool)? _drawn;

    /// <summary>The rim's color is a light one on a light glass.</summary>
    static readonly DependencyProperty RimProperty = DependencyProperty.Register("RimPaint", typeof(Brush), typeof(NotchBody), new(null, (d, _) => ((NotchBody)d).Draw(true)));

    public NotchBody()
    {
        IsHitTestVisible = false;
        AddVisualChild(_visual);
        SetResourceReference(RimProperty, "RimBrush");
    }

    public Contour Contour => _contour;
    /// <summary>The small round shape beside the pill, while there is one.</summary>
    public Contour? Drip => _drop;
    public double Ink => _ink;

    /// <param name="ink">1: all black. 0: only the glass under it.</param>
    /// <param name="rim">How much of the hairline there is that sets a black panel off from a dark window behind it. The glass has its own.</param>
    public void Show(Contour contour, Contour? drop, double ink, double rim)
    {
        (_contour, _drop, _ink, _rim) = (contour, drop, Math.Clamp(ink, 0, 1), Math.Clamp(rim, 0, 1));
        Draw(false);
    }

    void Draw(bool anyway)
    {
        var now = (_contour, _drop, _ink, _rim, true);
        if (!anyway && _drawn == now) return;
        _drawn = now;
        using var c = _visual.RenderOpen();
        if (_contour.Box.Width <= 0 || _contour.Box.Height <= 0) return;
        var fill = new SolidColorBrush(Color.FromArgb((byte)Math.Round(255 * Math.Max(Unseen, _ink)), 0, 0, 0));
        fill.Freeze();
        c.DrawGeometry(fill, null, _contour.Build());
        if (_drop is { } drop) c.DrawGeometry(fill, null, drop.Build());
        if (_rim * _ink < 0.01 || GetValue(RimProperty) is not Brush paint) return;
        var pen = new Pen(paint, 1);
        pen.Freeze();
        c.PushOpacity(_rim * _ink);
        if (_contour.Hangs) c.PushClip(new RectangleGeometry(new Rect(_contour.Box.Left - 40, 0.5, _contour.Box.Width + 80, _contour.Box.Height + 4)));
        c.DrawGeometry(null, pen, _contour.Build(inset: 0.5));
    }

    protected override int VisualChildrenCount => 1;
    protected override Visual GetVisualChild(int index) => _visual;
}
