using System.Windows;
using System.Windows.Media;

namespace Bisel.Theme.Liquid;

/// <summary>
/// Cards that stand out of the glass. An element says how far (<c>GlassRelief.SetRaised</c>), and the glass bends along its outline: it is one more primitive of the
/// same sheet, not a second pane over it. Only NectarLink's card uses it. Where there is no glass nothing of this shows.
/// </summary>
internal static class GlassRelief
{
    static readonly List<FrameworkElement> Cards = []; // before the properties, whose callbacks use it

    /// <summary>0: flat. 1: fully raised.</summary>
    public static readonly DependencyProperty RaisedProperty = DependencyProperty.RegisterAttached("Raised", typeof(double), typeof(GlassRelief), new(0.0, (d, e) =>
    {
        if (d is not FrameworkElement element) return;
        if (!Cards.Contains(element))
        {
            Cards.Add(element);
            element.LayoutUpdated += (_, _) => Look(element);
            element.IsVisibleChanged += (_, _) => Look(element);
        }
        Tell();
    }));

    public static double GetRaised(DependencyObject d) => (double)d.GetValue(RaisedProperty);
    public static void SetRaised(DependencyObject d, double value) => d.SetValue(RaisedProperty, value);

    static readonly DependencyProperty SeenProperty = DependencyProperty.RegisterAttached("Seen", typeof(Rect), typeof(GlassRelief), new(Rect.Empty));

    /// <summary>A card came, went, moved or rose. UI thread; once for each change, never while nothing changes.</summary>
    public static event Action? Changed;

    static void Tell() => Changed?.Invoke();

    /// <summary>WPF laid something out, somewhere. Only another place of this very card counts.</summary>
    static void Look(FrameworkElement element)
    {
        var now = element.IsVisible && PresentationSource.FromVisual(element)?.RootVisual is Visual root ? Place(element, root) : Rect.Empty;
        if ((Rect)element.GetValue(SeenProperty) == now) return;
        element.SetValue(SeenProperty, now);
        Tell();
    }

    static Rect Place(FrameworkElement element, Visual root) =>
        element.IsDescendantOf(root) ? element.TransformToAncestor(root).TransformBounds(new Rect(element.RenderSize)) : Rect.Empty;

    /// <summary>The raised cards that show in a window, with their corners.</summary>
    public static IEnumerable<(Rect Box, double Radius, double Raised)> In(Visual root)
    {
        foreach (var card in Cards)
            if (card.IsVisible && GetRaised(card) is > 0 and var raised && Place(card, root) is { IsEmpty: false, Width: > 8, Height: > 8 } box)
                yield return (box, PanelMetrics.CardRadius, raised);
    }
}
