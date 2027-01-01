using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Bisel.Core;
using Bisel.Shell;
using Bisel.Theme;

namespace Bisel.Modules.Stats;

/// <summary>The last two minutes of every sample the module took anyway: nothing is read for it.</summary>
internal sealed class StatsHistory
{
    public static readonly TimeSpan Length = TimeSpan.FromMinutes(2);

    public readonly record struct Point(DateTime At, double Cpu, double Memory, double? Gpu, double Down, double Up);

    readonly List<Point> _points = [];

    public IReadOnlyList<Point> Points => _points;
    public event Action? Changed;

    public void Add(Point p)
    {
        // One older than the line is long stays, so that the line starts at the edge.
        var old = _points.FindLastIndex(x => p.At - x.At > Length || x.At > p.At);
        if (old > 0) _points.RemoveRange(0, old);
        _points.Add(p);
        Changed?.Invoke();
    }
}

/// <summary>A line over the last two minutes, its area faintly filled. Draws only when a sample arrives while it can be seen.</summary>
internal sealed class HistoryLine : FrameworkElement
{
    readonly StatsHistory _history;
    readonly Func<StatsHistory.Point, double?> _value;
    readonly Func<StatsHistory.Point, double?>? _second;
    readonly double _least;

    /// <param name="least">What the top of the line stands for at least; more when a value is higher.</param>
    public HistoryLine(StatsHistory history, Func<StatsHistory.Point, double?> value, double least, Func<StatsHistory.Point, double?>? second = null)
    {
        (_history, _value, _second, _least) = (history, value, second, least);
        ClipToBounds = true;
        IsHitTestVisible = false;
        history.Changed += () => { if (IsVisible) InvalidateVisual(); };
        IsVisibleChanged += (_, _) => { if (IsVisible) InvalidateVisual(); };
    }

    protected override void OnRender(DrawingContext dc)
    {
        var points = _history.Points;
        if (points.Count < 2 || ActualWidth <= 0 || ActualHeight <= 0) return;
        var most = Math.Max(_least, points.Max(p => Math.Max(_value(p) ?? 0, _second?.Invoke(p) ?? 0)));
        if (_second is { } second) Draw(dc, points, second, most, (Brush)FindResource("TextTertiaryBrush"), filled: false);
        Draw(dc, points, _value, most, (Brush)FindResource("AccentBrush"), filled: true);
    }

    void Draw(DrawingContext dc, IReadOnlyList<StatsHistory.Point> points, Func<StatsHistory.Point, double?> value, double most, Brush brush, bool filled)
    {
        const double Thick = 1.75;
        var now = points[^1].At;
        var line = new StreamGeometry();
        var area = new StreamGeometry();
        using (var l = line.Open())
        using (var a = area.Open())
        {
            Point? last = null;
            void End() { if (last is { } p) a.LineTo(new(p.X, ActualHeight), false, false); last = null; }
            foreach (var p in points)
            {
                if (value(p) is not { } v) { End(); continue; }
                var at = new Point(ActualWidth * (1 - (now - p.At) / StatsHistory.Length), ActualHeight - Thick - (ActualHeight - 2 * Thick) * Math.Clamp(v / most, 0, 1));
                if (last is null)
                {
                    l.BeginFigure(at, false, false);
                    a.BeginFigure(new(at.X, ActualHeight), true, true);
                    a.LineTo(at, false, false);
                }
                else
                {
                    l.LineTo(at, true, true);
                    a.LineTo(at, false, false);
                }
                last = at;
            }
            End();
        }
        line.Freeze();
        area.Freeze();
        if (filled)
        {
            dc.PushOpacity(0.16);
            dc.DrawGeometry(brush, null, area);
            dc.Pop();
        }
        dc.DrawGeometry(null, new Pen(brush, Thick) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, line);
    }
}

/// <summary>This computer's own tab: one card for each reading, with how it went in the last two minutes.</summary>
internal sealed class StatsTab : Grid
{
    public StatsTab(StatsState s, StatsHistory history)
    {
        Margin = PanelMetrics.Page;
        var cpu = Card("CPU", Value(s, nameof(StatsState.CpuText)), new HistoryLine(history, p => p.Cpu, 100));
        var memory = Card(L.T("stats.memory"), Value(s, nameof(StatsState.RamText), 20), new HistoryLine(history, p => p.Memory, 100));
        var gpu = Card("GPU", Value(s, nameof(StatsState.GpuText)), new HistoryLine(history, p => p.Gpu, 100));

        FrameworkElement Rate(string arrow, string path, string brush)
        {
            var mark = new TextBlock { Text = arrow + " ", FontSize = 20, FontWeight = FontWeights.SemiBold };
            mark.SetResourceReference(TextBlock.ForegroundProperty, brush);
            return new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 20, 0), Children = { mark, Value(s, path, 20) } };
        }
        var rates = new StackPanel { Orientation = Orientation.Horizontal, Children = { Rate("↓", nameof(StatsState.NetDownText), "AccentTextBrush"), Rate("↑", nameof(StatsState.NetUpText), "TextTertiaryBrush") } };
        var net = Card(L.T("stats.network"), rates, new HistoryLine(history, p => p.Down, 100 * 1024, p => p.Up));

        var ring = new BatteryRing(64, 5, 18) { HorizontalAlignment = HorizontalAlignment.Left };
        var how = UiKit.Text("");
        how.VerticalAlignment = VerticalAlignment.Center;
        how.Margin = new Thickness(14, 0, 0, 0);
        DockPanel.SetDock(ring, Dock.Left);
        var battery = Card(L.T("stats.battery"), null, new DockPanel { Children = { ring, how } });

        for (var i = 0; i < 5; i++) ColumnDefinitions.Add(new ColumnDefinition { Width = i % 2 == 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(PanelMetrics.Gap) });
        for (var i = 0; i < 3; i++) RowDefinitions.Add(new RowDefinition { Height = i % 2 == 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(PanelMetrics.Gap) });
        foreach (var (card, column, row) in new[] { (cpu, 0, 0), (gpu, 2, 0), (memory, 4, 0), (net, 0, 2), (battery, 4, 2) })
        {
            SetColumn(card, column);
            SetRow(card, row);
            Children.Add(card);
        }

        UiKit.Watch(this, s, () =>
        {
            battery.Visibility = s.HasBattery ? Visibility.Visible : Visibility.Collapsed;
            SetColumnSpan(net, s.HasBattery ? 3 : 5);
            how.Text = s.IsCharging ? L.T("stats.charging") : L.T("stats.on-battery");
            ring.Show(new PeekGauge(s.BatteryPercent ?? 0, s.IsCharging, $"{L.T("stats.battery")} {s.BatteryText}"), sweep: false);
        }, nameof(StatsState.HasBattery), nameof(StatsState.IsCharging), nameof(StatsState.BatteryPercent));
    }

    static TextBlock Value(StatsState s, string path, double size = 26) => UiKit.Bind(TabKit.Number(size), TextBlock.TextProperty, s, path);

    static Border Card(string title, FrameworkElement? value, FrameworkElement body)
    {
        var name = UiKit.Text(title);
        name.FontWeight = FontWeights.SemiBold;
        var top = new StackPanel { Children = { name } };
        if (value is not null) top.Children.Add(value);
        DockPanel.SetDock(top, Dock.Top);
        body.Margin = new Thickness(0, 8, 0, 0);
        var card = TabKit.Surface(new DockPanel { Children = { top, body } }, 16);
        AutomationProperties.SetName(card, title);
        return card;
    }
}
