using System.Windows;
using System.Windows.Media;
using Bisel.Core;

namespace Bisel.Theme;

/// <summary>The thumb of a toggle switch: a white capsule that slides on a spring, and stretches while it is held. It fades the colored track in with it.</summary>
internal sealed class SwitchThumb : FrameworkElement
{
    public static readonly DependencyProperty OnProperty = DependencyProperty.Register(nameof(On), typeof(bool?), typeof(SwitchThumb), new PropertyMetadata(false, (d, _) => ((SwitchThumb)d).Move()));
    public static readonly DependencyProperty DownProperty = DependencyProperty.Register(nameof(Down), typeof(bool), typeof(SwitchThumb), new PropertyMetadata(false, (d, _) => ((SwitchThumb)d).Move()));
    public static readonly DependencyProperty TrackProperty = DependencyProperty.Register(nameof(Track), typeof(UIElement), typeof(SwitchThumb), new PropertyMetadata(null, (d, _) => ((SwitchThumb)d).Paint()));
    const double W = 42, H = 22, Edge = 2, Rest = 25;
    static readonly Brush Shade = Frozen(Color.FromArgb(0x2E, 0, 0, 0));
    readonly DrawingVisual _visual = new();
    Spring _at, _wide = new(Rest);
    bool _running;
    TimeSpan _last;

    public bool? On { get => (bool?)GetValue(OnProperty); set => SetValue(OnProperty, value); }
    public bool Down { get => (bool)GetValue(DownProperty); set => SetValue(DownProperty, value); }
    public UIElement? Track { get => (UIElement?)GetValue(TrackProperty); set => SetValue(TrackProperty, value); }

    public SwitchThumb()
    {
        (Width, Height, IsHitTestVisible) = (W, H, false);
        AddVisualChild(_visual);
        Unloaded += (_, _) => Stop();
        Paint();
    }

    void Move()
    {
        double at = On == true ? 1 : 0, wide = Down ? Rest + 4 : Rest;
        if (!Motion.Enabled || !IsLoaded) { _at.Set(at); _wide.Set(wide); Paint(); return; }
        _at.To(at, 0.32, 0.82);
        _wide.To(wide, 0.22, 0.9);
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
        _at.Step(by, 0.002);
        _wide.Step(by, 0.02);
        Paint();
        if (_at.Resting && _wide.Resting) Stop();
    }

    void Stop()
    {
        if (!_running) return;
        _running = false;
        CompositionTarget.Rendering -= OnFrame;
        _at.Set(_at.Goal);
        _wide.Set(_wide.Goal);
        Paint();
    }

    void Paint()
    {
        if (Track is { } track) track.Opacity = Math.Clamp(_at.Value, 0, 1);
        var x = Edge + (W - 2 * Edge - _wide.Value) * Math.Clamp(_at.Value, -0.04, 1.04);
        using var c = _visual.RenderOpen();
        var r = (H - 2 * Edge) / 2;
        c.DrawRoundedRectangle(Shade, null, new Rect(x, Edge + 0.75, _wide.Value, H - 2 * Edge), r, r);
        c.DrawRoundedRectangle(Brushes.White, null, new Rect(x, Edge, _wide.Value, H - 2 * Edge), r, r);
    }

    static Brush Frozen(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }

    protected override int VisualChildrenCount => 1;
    protected override Visual GetVisualChild(int index) => _visual;
}
