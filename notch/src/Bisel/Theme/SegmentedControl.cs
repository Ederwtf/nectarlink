using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Bisel.Core;

namespace Bisel.Theme;

/// <summary>A row of choices in one capsule. The raised capsule under the chosen one slides to the next on a spring, and takes its width.</summary>
internal sealed class SegmentedControl : Grid
{
    readonly Border _thumb = new() { HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(12), Margin = new Thickness(2) };
    readonly TranslateTransform _shift = new();
    readonly List<RadioButton> _items = [];
    Spring _x, _w;
    bool _running, _placed, _quiet;
    TimeSpan _last;

    public SegmentedControl(IReadOnlyList<string> choices, int selected, Action<int> choose, IReadOnlyList<string>? names = null)
    {
        Height = 28;
        var track = new Border { CornerRadius = new CornerRadius(14) };
        track.SetResourceReference(Border.BackgroundProperty, "ControlBrush");
        _thumb.SetResourceReference(Border.BackgroundProperty, "RaisedBrush");
        _thumb.RenderTransform = _shift;
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2) };
        var group = Guid.NewGuid().ToString("N");
        for (var i = 0; i < choices.Count; i++)
        {
            var at = i;
            var item = new RadioButton { Style = (Style)Application.Current.FindResource("SegmentButton"), Content = choices[i], GroupName = group, IsChecked = i == selected };
            AutomationProperties.SetName(item, names?[i] ?? choices[i]);
            if (names is not null) item.ToolTip = names[i];
            item.Checked += (_, _) => { if (!_quiet) choose(at); Follow(animate: true); };
            _items.Add(item);
            row.Children.Add(item);
        }
        Children.Add(track);
        Children.Add(_thumb);
        Children.Add(row);
        row.SizeChanged += (_, _) => Follow(animate: false);
        // A bold label is wider than a regular one, so the others move when the choice does.
        row.LayoutUpdated += (_, _) => { if (_placed && !_running) Follow(animate: false); };
        Unloaded += (_, _) => Stop();
    }

    /// <summary>Shows another choice, made somewhere else, or none (-1). Nobody is told.</summary>
    public void Select(int index)
    {
        _quiet = true;
        for (var i = 0; i < _items.Count; i++) _items[i].IsChecked = i == index;
        _quiet = false;
        if (index < 0) Follow(animate: false);
    }

    void Follow(bool animate)
    {
        var item = _items.Find(i => i.IsChecked == true);
        _thumb.Visibility = item is null ? Visibility.Collapsed : Visibility.Visible;
        if (item is null) _placed = false; // the next choice appears where it is
        if (item is null || item.ActualWidth == 0) return;
        if (animate) UpdateLayout();
        double x = item.TranslatePoint(default, this).X - 2, w = item.ActualWidth;
        if (_placed && _x.Goal == x && _w.Goal == w) return;
        if (!animate || !_placed || !Motion.Enabled)
        {
            if (_running) { _x.To(x, 0.32, 0.8); _w.To(w, 0.32, 0.9); return; }
            _x.Set(x); _w.Set(w);
            _placed = true;
            Paint();
            return;
        }
        _x.To(x, 0.32, 0.8);
        _w.To(w, 0.32, 0.9);
        if (_running) return;
        (_running, _last) = (true, default);
        CompositionTarget.Rendering += OnFrame;
    }

    void OnFrame(object? sender, EventArgs e)
    {
        var now = ((RenderingEventArgs)e).RenderingTime;
        if (now == _last) return;
        var by = _last == default ? 1 / 60.0 : Math.Min((now - _last).TotalSeconds, 0.034);
        _last = now;
        _x.Step(by, 0.1);
        _w.Step(by, 0.1);
        Paint();
        if (_x.Resting && _w.Resting) Stop();
    }

    void Stop()
    {
        if (!_running) return;
        _running = false;
        CompositionTarget.Rendering -= OnFrame;
    }

    void Paint() => (_shift.X, _thumb.Width) = (_x.Value, Math.Max(0, _w.Value));
}
