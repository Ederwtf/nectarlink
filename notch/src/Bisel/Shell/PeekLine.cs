using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;
using Glyphs = Bisel.Theme.Glyphs;
using Bisel.Core;
using Bisel.Theme;

namespace Bisel.Shell;

/// <summary>The peek's one line (<see cref="IShell.Peek(PeekContent, int)"/>), shared by the main pill and the satellites: glyph or drawn
/// icon, text, and an optional battery ring.</summary>
internal sealed class PeekLine : StackPanel
{
    readonly TextBlock _glyph, _text, _bolt;
    readonly Path _icon;
    readonly BatteryRing _ring = new() { Margin = new Thickness(8, 0, 0, 0), Visibility = Visibility.Collapsed };
    readonly LevelBar _bar = new() { Margin = new Thickness(4, 0, 4, 0), Visibility = Visibility.Collapsed };

    public PeekLine()
    {
        Orientation = Orientation.Horizontal;
        HorizontalAlignment = HorizontalAlignment.Center;
        _glyph = UiKit.Glyph("", 14);
        _glyph.VerticalAlignment = VerticalAlignment.Center;
        _glyph.Margin = new Thickness(0, 0, 8, 0);
        _icon = UiKit.LineIcon(null, 14, "TextPrimaryBrush");
        _icon.Margin = new Thickness(0, 0, 8, 0);
        _text = new TextBlock { FontSize = 13, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, MaxWidth = 320, TextTrimming = TextTrimming.CharacterEllipsis };
        _bolt = UiKit.Glyph(Glyphs.Bolt, 11, "TextPrimaryBrush");
        _bolt.VerticalAlignment = VerticalAlignment.Center;
        _bolt.Margin = new Thickness(8, 0, -5, 0);
        Children.Add(_glyph);
        Children.Add(_icon);
        Children.Add(_bar);
        Children.Add(_text);
        Children.Add(_bolt);
        Children.Add(_ring);
    }

    /// <summary>Shows <paramref name="c"/>. <paramref name="appearing"/>: the peek was not showing, so a ring sweeps in from empty.</summary>
    public void Show(PeekContent c, bool appearing)
    {
        var drawn = c.Icon is not null;
        _glyph.Visibility = drawn ? Visibility.Collapsed : Visibility.Visible;
        _icon.Visibility = drawn ? Visibility.Visible : Visibility.Collapsed;
        if (drawn) { _icon.Data = c.Icon; _icon.SetResourceReference(Shape.StrokeProperty, c.BrushKey); }
        else { _glyph.Text = c.Glyph; _glyph.SetResourceReference(TextBlock.ForegroundProperty, c.BrushKey); }
        _text.Text = c.Text;
        var barWasShown = _bar.Visibility == Visibility.Visible;
        _bar.Visibility = c.Bar is null ? Visibility.Collapsed : Visibility.Visible;
        // Beside a bar the value keeps its place, whatever its digits.
        (_text.MinWidth, _text.TextAlignment) = c.Bar is null ? (0, TextAlignment.Left) : (44, TextAlignment.Right);
        if (c.Bar is { } bar) _bar.Show(bar, animate: barWasShown && !appearing);
        var ringWasShown = _ring.Visibility == Visibility.Visible;
        _bolt.Visibility = c.Gauge is { Charging: true } ? Visibility.Visible : Visibility.Collapsed;
        _ring.Visibility = c.Gauge is null ? Visibility.Collapsed : Visibility.Visible;
        if (c.Gauge is { } g) _ring.Show(g, sweep: appearing || !ringWasShown);
    }
}

/// <summary>A level as a thin white bar (the volume). It follows a change on a spring, so holding a key does not make it step.</summary>
internal sealed class LevelBar : FrameworkElement
{
    const double Thick = 6;
    readonly DrawingVisual _visual = new();
    Spring _level;
    bool _running;
    TimeSpan _last;

    public LevelBar()
    {
        (Width, Height, VerticalAlignment, IsHitTestVisible) = (112, Thick, VerticalAlignment.Center, false);
        AddVisualChild(_visual);
        Unloaded += (_, _) => Stop();
        IsVisibleChanged += (_, _) => { if (!IsVisible) Stop(); };
    }

    /// <param name="level">0 to 1.</param>
    public void Show(double level, bool animate)
    {
        level = Math.Clamp(level, 0, 1);
        if (!animate || !Motion.Enabled) { _level.Set(level); Paint(); return; }
        _level.To(level, 0.18, 1);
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
        _level.Step(by, 0.002);
        Paint();
        if (_level.Resting) Stop();
    }

    void Stop()
    {
        if (!_running) return;
        _running = false;
        CompositionTarget.Rendering -= OnFrame;
        _level.Set(_level.Goal);
        Paint();
    }

    void Paint()
    {
        using var c = _visual.RenderOpen();
        c.DrawRoundedRectangle((Brush)FindResource("ControlHoverBrush"), null, new Rect(0, 0, Width, Thick), Thick / 2, Thick / 2);
        var w = Width * Math.Clamp(_level.Value, 0, 1);
        if (w < 0.5) return;
        c.PushClip(new RectangleGeometry(new Rect(0, 0, Width, Thick), Thick / 2, Thick / 2));
        c.DrawRoundedRectangle((Brush)FindResource("TextPrimaryBrush"), null, new Rect(Math.Min(0, w - Thick), 0, Math.Max(w, Thick), Thick), Thick / 2, Thick / 2);
        c.Pop();
    }

    protected override int VisualChildrenCount => 1;
    protected override Visual GetVisualChild(int index) => _visual;
}

/// <summary>
/// A battery ring: a track and an arc from the top, clockwise, proportional to the level, with the level's
/// number in the centre. Success from 20% (and while charging), warning from 10% to 19%, danger below 10%; the track is that colour, faint.
/// The arc sweeps in from empty in 400 ms and moves between levels in 250 ms, easing out; with reduced motion it arrives drawn.
/// </summary>
internal sealed class BatteryRing : RangeBase
{
    /// <summary>As tall as the pill's line allows without making it taller (the pill is 38 high).</summary>
    public const double Diameter = 24;
    readonly Grid _content = new();
    readonly RingArc _arc = new();
    readonly TextBlock _number = new()
    {
        FontSize = 9, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(0, 0, 0, 1),
    };

    public BatteryRing() : this(Diameter, 2.5, 9) { }

    public BatteryRing(double size, double stroke, double number)
    {
        Width = Height = size;
        (_arc.Stroke, _number.FontSize) = (stroke, number);
        VerticalAlignment = VerticalAlignment.Center;
        Focusable = IsTabStop = false;
        Minimum = 0;
        Maximum = 100;
        Typography.SetNumeralAlignment(_number, FontNumeralAlignment.Tabular);
        _number.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
        _content.Children.Add(_arc);
        _content.Children.Add(_number);
        AddVisualChild(_content);
    }

    protected override int VisualChildrenCount => 1;
    protected override Visual GetVisualChild(int index) => _content;
    protected override Size MeasureOverride(Size constraint) { _content.Measure(constraint); return new Size(Width, Height); }
    protected override Size ArrangeOverride(Size arrangeBounds) { _content.Arrange(new Rect(arrangeBounds)); return arrangeBounds; }
    protected override AutomationPeer OnCreateAutomationPeer() => new RingPeer(this);

    public void Show(PeekGauge g, bool sweep)
    {
        var level = Math.Clamp(g.Level, 0, 100);
        Value = level;
        _number.Text = level.ToString(System.Globalization.CultureInfo.InvariantCulture);
        AutomationProperties.SetName(this, g.Name);
        var key = g.Charging || level >= 20 ? "SuccessBrush" : level >= 10 ? "WarningBrush" : "DangerBrush";
        _arc.SetResourceReference(RingArc.BrushProperty, key);
        var from = sweep ? 0 : _arc.Level;
        _arc.BeginAnimation(RingArc.LevelProperty, null);
        _arc.Level = level;
        if (!Motion.Enabled || Motion.Instant || Math.Abs(from - level) < 0.5) return;
        _arc.BeginAnimation(RingArc.LevelProperty, new DoubleAnimation(from, level, TimeSpan.FromMilliseconds(sweep ? 400 : 250))
            { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }, FillBehavior = FillBehavior.Stop });
    }

    /// <summary>A read-only progress bar for assistive technology: "Battery 80%", 80 of 100.</summary>
    sealed class RingPeer(BatteryRing owner) : RangeBaseAutomationPeer(owner), IRangeValueProvider
    {
        protected override string GetClassNameCore() => nameof(BatteryRing);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ProgressBar;
        protected override List<AutomationPeer>? GetChildrenCore() => null;
        public override object? GetPattern(PatternInterface pattern) => pattern == PatternInterface.RangeValue ? this : base.GetPattern(pattern);
        bool IRangeValueProvider.IsReadOnly => true;
        void IRangeValueProvider.SetValue(double value) => throw new ElementNotEnabledException();
        double IRangeValueProvider.Value => owner.Value;
        double IRangeValueProvider.Minimum => owner.Minimum;
        double IRangeValueProvider.Maximum => owner.Maximum;
        double IRangeValueProvider.SmallChange => 0;
        double IRangeValueProvider.LargeChange => 0;
    }
}

/// <summary>A ring and how much of it is there: an arc from the top, clockwise, over a faint track.</summary>
internal sealed class RingArc : FrameworkElement
{
    public double Stroke { get; set; } = 2.5;
    public static readonly DependencyProperty LevelProperty = DependencyProperty.Register(nameof(Level), typeof(double), typeof(RingArc),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty BrushProperty = DependencyProperty.Register(nameof(Brush), typeof(Brush), typeof(RingArc),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public double Level { get => (double)GetValue(LevelProperty); set => SetValue(LevelProperty, value); }
    public Brush? Brush { get => (Brush?)GetValue(BrushProperty); set => SetValue(BrushProperty, value); }

    protected override void OnRender(DrawingContext dc)
    {
        if (Brush is not { } brush) return;
        var r = (Math.Min(ActualWidth, ActualHeight) - Stroke) / 2;
        var c = new Point(ActualWidth / 2, ActualHeight / 2);
        var track = brush.Clone();
        track.Opacity = 0.25;
        dc.DrawEllipse(null, new Pen(track, Stroke), c, r, r);
        var v = Math.Clamp(Level, 0, 100);
        if (v <= 0) return;
        var pen = new Pen(brush, Stroke) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        if (v >= 100) { dc.DrawEllipse(null, pen, c, r, r); return; }
        var angle = v / 100 * 2 * Math.PI;
        var start = new Point(c.X, c.Y - r);
        var end = new Point(c.X + r * Math.Sin(angle), c.Y - r * Math.Cos(angle));
        var g = new StreamGeometry();
        using (var ctx = g.Open())
        {
            ctx.BeginFigure(start, false, false);
            ctx.ArcTo(end, new Size(r, r), 0, v > 50, SweepDirection.Clockwise, true, false);
        }
        g.Freeze();
        dc.DrawGeometry(null, pen, g);
    }
}
