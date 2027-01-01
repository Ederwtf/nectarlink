using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Bisel.Core;
using Bisel.Shell;
using Bisel.Theme;

namespace Bisel.Modules.Pomodoro;

/// <summary>The timer's own tab: what is left, on a ring that empties, and how long it runs.</summary>
internal sealed class TimerTab : Grid
{
    public TimerTab(TimerState s, IReadOnlyList<int> presets, Action toggle, Action<int> setMinutes)
    {
        Margin = PanelMetrics.Page;
        var ring = new RingArc { Width = 204, Height = 204, Stroke = 9, Level = 100 };
        ring.SetResourceReference(RingArc.BrushProperty, "AccentBrush");
        var time = UiKit.Bind(TabKit.Number(46), TextBlock.TextProperty, s, nameof(TimerState.Text));
        time.HorizontalAlignment = HorizontalAlignment.Center;
        var status = UiKit.Bind(UiKit.Text(""), TextBlock.TextProperty, s, nameof(TimerState.Status));
        status.HorizontalAlignment = HorizontalAlignment.Center;
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { time, status } };

        var go = new Button { Style = (Style)Application.Current.FindResource("AccentButton"), Width = 112, Height = 32 };
        go.Click += (_, _) => toggle();
        var reset = new Button { Content = L.T("timer.reset"), Width = 112, Height = 32, Margin = new Thickness(8, 0, 0, 0) };
        reset.Click += (_, _) => setMinutes(s.Minutes);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 18, 0, 0), Children = { go, reset } };
        var clock = TabKit.Surface(new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { new Grid { Children = { ring, words } }, buttons } });

        var tiles = presets.Select(m =>
        {
            var tile = new Button { Style = (Style)Application.Current.FindResource("TileButton") };
            AutomationProperties.SetName(tile, L.P("timer.minutes-tip", m));
            var number = TabKit.Number(30);
            number.Text = m.ToString();
            var unit = UiKit.Text(L.T("timer.min"));
            unit.Margin = new Thickness(5, 0, 0, 0);
            tile.Content = new BaselineRow { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Children = { number, unit } };
            tile.Click += (_, _) => setMinutes(m);
            return (Minutes: m, Tile: tile, Number: number);
        }).ToArray();

        Button Step(string glyph, string tip, int by)
        {
            var b = new Button { Style = (Style)Application.Current.FindResource("RoundButton"), Content = glyph, ToolTip = tip, Width = 36 };
            AutomationProperties.SetName(b, tip);
            b.Click += (_, _) => setMinutes(Math.Clamp(s.Minutes + by, 1, 180));
            return b;
        }
        var less = Step("\uE921", L.T("timer.less.tip"), -1);
        var more = Step(Glyphs.Add, L.T("timer.more.tip"), 1);
        var length = TabKit.Number(20);
        length.Width = 92;
        length.TextAlignment = TextAlignment.Center;
        length.VerticalAlignment = VerticalAlignment.Center;
        var steps = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Children = { less, length, more } };
        DockPanel.SetDock(steps, Dock.Right);
        var name = UiKit.Text(L.T("timer.length"));
        name.FontWeight = FontWeights.SemiBold;
        name.VerticalAlignment = VerticalAlignment.Center;
        // Transparent, so that the wheel works anywhere on it.
        var set = TabKit.Surface(new DockPanel { Background = System.Windows.Media.Brushes.Transparent, Children = { steps, name } }, 16);
        set.ToolTip = L.T("timer.scroll-to-change-the-length.tip");
        set.MouseWheel += (_, e) => { e.Handled = true; if (!s.IsActive) setMinutes(Math.Clamp(s.Minutes + Math.Sign(e.Delta), 1, 180)); };

        Children.Add(TabKit.Beside((300, clock), (0, TabKit.Stacked(
            (0, TabKit.Beside((0, tiles[0].Tile), (0, tiles[1].Tile))),
            (0, TabKit.Beside((0, tiles[2].Tile), (0, tiles[3].Tile))),
            (72, set)))));

        UiKit.Watch(this, s, () =>
        {
            go.Content = s.IsRunning ? L.T("timer.pause") : L.T("timer.start");
            length.Text = $"{s.Minutes} {L.T("timer.min")}";
            // While one runs or waits, its length stays what it is: a wrong press would throw it away.
            less.IsEnabled = !s.IsActive && s.Minutes > 1;
            more.IsEnabled = !s.IsActive && s.Minutes < 180;
            foreach (var t in tiles) t.Number.SetResourceReference(TextBlock.ForegroundProperty, t.Minutes == s.Minutes ? "AccentTextBrush" : "TextPrimaryBrush");
        }, nameof(TimerState.IsRunning), nameof(TimerState.IsActive), nameof(TimerState.Minutes));
        UiKit.Watch(ring, s, () => ring.Level = s.Left * 100, nameof(TimerState.Left));
    }
}
