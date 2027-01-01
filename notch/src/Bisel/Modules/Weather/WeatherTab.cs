using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Bisel.Core;
using Bisel.Shell;
using Bisel.Theme;

namespace Bisel.Modules.Weather;

/// <summary>The forecast's own tab: now, the next hours and the next days.</summary>
internal sealed class WeatherTab : Grid
{
    readonly WeatherState _s;
    readonly FrameworkElement _ready;
    readonly ContentControl _other = new() { IsTabStop = false, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
    readonly Action _pick, _retry;
    readonly UniformGrid _hours = new() { Rows = 1 }, _days = new() { Rows = 1 };
    readonly TextBlock _note = UiKit.Text("", "Muted");
    (WeatherStatus, string)? _told;

    public WeatherTab(WeatherState state, WeatherService svc, IShell shell)
    {
        _s = state;
        Margin = PanelMetrics.Page;
        _pick = () => shell.OpenSettings("weather");
        _retry = svc.Refresh;

        TextBlock Line(double size, string path, string? brush = null, FontWeight? weight = null)
        {
            var t = new TextBlock { FontSize = size, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, FontWeight = weight ?? FontWeights.Normal };
            if (brush is not null) t.SetResourceReference(TextBlock.ForegroundProperty, brush);
            return UiKit.Bind(t, TextBlock.TextProperty, _s, path);
        }

        var icon = WeatherIcons.Bound(88, _s, nameof(WeatherState.Symbol));
        icon.Margin = new Thickness(0, 2, 0, -8); // the pictures have room of their own around them
        var now = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                Line(13, nameof(WeatherState.PlaceName), weight: FontWeights.SemiBold), icon,
                Line(44, nameof(WeatherState.TempText), weight: FontWeights.SemiBold), Line(14, nameof(WeatherState.ConditionText)),
                Line(12, nameof(WeatherState.DetailText), "TextSecondaryBrush"),
            },
        };

        // The forecast's source, which its license asks to name; it opens the place there.
        var source = new Button { Style = (Style)Application.Current.FindResource("LinkButton"), Content = "Yr", FontSize = 11, ToolTip = L.T("weather.open-on-yr-no.tip"), Margin = new Thickness(8, 0, 0, 0) };
        source.SetResourceReference(Control.ForegroundProperty, "TextTertiaryBrush");
        System.Windows.Automation.AutomationProperties.SetName(source, L.T("weather.open-on-yr-no.tip"));
        source.Click += (_, _) => { svc.OpenYr(); shell.ClosePanel(); };
        _note.TextWrapping = TextWrapping.NoWrap;
        _note.TextTrimming = TextTrimming.CharacterEllipsis;
        var foot = new DockPanel { VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, -6) };
        DockPanel.SetDock(source, Dock.Right);
        foot.Children.Add(source);
        foot.Children.Add(_note);
        now.Margin = new Thickness(0, 0, 0, 14);

        _ready = TabKit.Beside((220, TabKit.Surface(new Grid { Children = { now, foot } })), (0, TabKit.Stacked(
            (0, TabKit.Surface(Titled(L.T("weather.next-hours"), _hours), 16)),
            (0, TabKit.Surface(Titled(L.T("weather.next-days"), _days), 16)))));
        Children.Add(_ready);
        Children.Add(_other);
        UiKit.Watch(this, _s, Sync, nameof(WeatherState.Status), nameof(WeatherState.Days), nameof(WeatherState.Hours), nameof(WeatherState.Message), nameof(WeatherState.Stale), nameof(WeatherState.UpdatedText));
    }

    static FrameworkElement Titled(string title, FrameworkElement body)
    {
        var t = UiKit.Text(title);
        t.FontWeight = FontWeights.SemiBold;
        DockPanel.SetDock(t, Dock.Top);
        body.VerticalAlignment = VerticalAlignment.Center;
        return new DockPanel { Children = { t, body } };
    }

    void Sync()
    {
        var ready = _s.Status == WeatherStatus.Ready;
        _ready.Visibility = ready ? Visibility.Visible : Visibility.Collapsed;
        _other.Visibility = ready ? Visibility.Collapsed : Visibility.Visible;
        if (!ready)
        {
            if (_told == (_s.Status, _s.Message)) return;
            _told = (_s.Status, _s.Message);
            _other.Content = _s.Status switch
            {
                WeatherStatus.NoPlace => TabKit.Nothing(WeatherModule.Sun, L.T("weather.pick-a-place"), L.T("weather.search-for-your-town-in-settings"), L.T("weather.pick-a-place"), _pick),
                WeatherStatus.Loading => TabKit.Nothing(WeatherModule.Sun, L.T("weather.loading-forecast"), L.T("weather.fetching-the-forecast-from-yr-no")),
                _ => TabKit.Nothing(WeatherModule.Sun, L.T("weather.could-not-load-the-forecast"), _s.Message, L.T("weather.retry"), _retry),
            };
            return;
        }
        _told = null;
        // A failed refresh says so in place of the time, in the warning color.
        var warn = _s.Stale && _s.Message.Length > 0;
        _note.Text = warn ? _s.Message : _s.UpdatedText;
        _note.ToolTip = warn ? $"{_s.Message} {_s.UpdatedText}." : null;
        _note.SetResourceReference(TextBlock.ForegroundProperty, warn ? "WarningBrush" : "TextTertiaryBrush");
        Fill(_hours, _s.Hours.Select(h => WeatherCard.Column(h.Time, h.Symbol, h.Temp, null, h.Tip)));
        Fill(_days, _s.Days.Select(d => WeatherCard.Column(d.Name, d.Symbol, d.High, d.Low, d.Tip)));
    }

    static void Fill(UniformGrid row, IEnumerable<FrameworkElement> columns)
    {
        row.Children.Clear();
        foreach (var c in columns) row.Children.Add(c);
        row.Columns = Math.Max(1, row.Children.Count);
    }
}
