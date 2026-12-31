using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Bisel.Core;

namespace Bisel.Theme;

/// <summary>
/// Five bars that move with what plays (<see cref="AudioMeter"/>). They draw 15 times a second, and only while something plays, the bars can be seen and
/// movement is allowed; otherwise they stand and cost nothing.
/// </summary>
internal sealed class SoundBars : FrameworkElement
{
    const int Bars = 5;
    static readonly double[] Share = [0.55, 0.85, 1, 0.8, 0.6];
    readonly DrawingVisual _visual = new();
    readonly double[] _now = new double[Bars], _seed = new double[Bars];
    readonly Random _random = new(7);
    readonly double _bar, _gap, _height;
    DispatcherTimer? _timer;
    double _loud = 0.25;
    bool _playing;
    Brush _brush = Brushes.White;

    public SoundBars(double bar = 2.5, double gap = 2, double height = 14)
    {
        (_bar, _gap, _height) = (bar, gap, height);
        Width = Bars * bar + (Bars - 1) * gap;
        Height = height;
        IsHitTestVisible = false;
        VerticalAlignment = VerticalAlignment.Center;
        AddVisualChild(_visual);
        IsVisibleChanged += (_, _) => Update();
        Loaded += (_, _) => { Motion.Changed += Update; Update(); };
        Unloaded += (_, _) => { Motion.Changed -= Update; _timer?.Stop(); };
        Rest();
    }

    public bool Playing { get => _playing; set { if (_playing == value) return; _playing = value; Update(); } }

    public Color Color { set { var b = new SolidColorBrush(value); b.Freeze(); _brush = b; Draw(); } }

    /// <summary>Settings: the bars never move.</summary>
    internal static bool Still { get; set; }

    void Update()
    {
        if (_playing && IsVisible && Motion.Enabled && !Still)
        {
            if (_timer is null)
            {
                _timer = new DispatcherTimer(DispatcherPriority.Render, Dispatcher) { Interval = TimeSpan.FromMilliseconds(66) };
                _timer.Tick += (_, _) => Tick();
            }
            _timer.Start();
        }
        else { _timer?.Stop(); Rest(); }
    }

    void Rest()
    {
        for (var i = 0; i < Bars; i++) _now[i] = _playing ? Share[i] * 0.7 : 0.18;
        Draw();
    }

    void Tick()
    {
        // The ear hears loudness as a power, and music rarely leaves the upper half of the meter.
        var peak = Math.Pow(Math.Clamp(AudioMeter.Peak(), 0, 1), 0.7);
        _loud = Math.Max(peak, _loud * 0.86);
        for (var i = 0; i < Bars; i++)
        {
            _seed[i] = _seed[i] * 0.55 + _random.NextDouble() * 0.45;
            var to = Math.Clamp(0.16 + Share[i] * _loud * (0.35 + 1.1 * _seed[i]), 0.16, 1);
            _now[i] += (to - _now[i]) * (to > _now[i] ? 0.65 : 0.35);
        }
        Draw();
    }

    void Draw()
    {
        using var c = _visual.RenderOpen();
        for (var i = 0; i < Bars; i++)
        {
            var h = Math.Max(_bar, _height * _now[i]);
            c.DrawRoundedRectangle(_brush, null, new Rect(i * (_bar + _gap), (_height - h) / 2, _bar, h), _bar / 2, _bar / 2);
        }
    }

    protected override int VisualChildrenCount => 1;
    protected override Visual GetVisualChild(int index) => _visual;
}
