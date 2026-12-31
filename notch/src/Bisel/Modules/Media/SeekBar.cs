using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Bisel.Core;

namespace Bisel.Modules.Media;

/// <summary>Where the song is: a thin white line. When the player can seek, it thickens under the pointer and a click or drag raises
/// <see cref="SeekRequested"/> (0..1) on release; with the keyboard, the arrow keys do it in steps of 2 %.</summary>
public sealed class SeekBar : FrameworkElement
{
    const double Rest = 4, Held = 8;
    public static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(nameof(Progress), typeof(double), typeof(SeekBar),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty IsSeekableProperty = DependencyProperty.Register(nameof(IsSeekable), typeof(bool), typeof(SeekBar),
        new PropertyMetadata(false, (d, e) => { var bar = (SeekBar)d; bar.Focusable = (bool)e.NewValue; bar.Restyle(); }));
    static readonly DependencyProperty FillProperty = DependencyProperty.Register("Fill", typeof(Brush), typeof(SeekBar), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    static readonly DependencyProperty TrackProperty = DependencyProperty.Register("Track", typeof(Brush), typeof(SeekBar), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public double Progress { get => (double)GetValue(ProgressProperty); set => SetValue(ProgressProperty, value); }
    public bool IsSeekable { get => (bool)GetValue(IsSeekableProperty); set => SetValue(IsSeekableProperty, value); }
    public event Action<double>? SeekRequested;

    bool _dragging, _running;
    double _dragFraction;
    Spring _thick;
    TimeSpan _last;

    public SeekBar()
    {
        Height = 16;
        _thick.Set(Rest);
        SetResourceReference(FillProperty, "TextPrimaryBrush");
        SetResourceReference(TrackProperty, "ControlPressedBrush");
        SetResourceReference(FocusVisualStyleProperty, "FocusRingRow");
        MouseEnter += (_, _) => Restyle();
        MouseLeave += (_, _) => Restyle();
        Unloaded += (_, _) => Stop();
    }

    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        double h = _thick.Value, y = (ActualHeight - h) / 2, w = ActualWidth * Math.Clamp(_dragging ? _dragFraction : Progress, 0, 1);
        var whole = new RectangleGeometry(new Rect(0, y, ActualWidth, h), h / 2, h / 2);
        whole.Freeze();
        dc.PushClip(whole);
        dc.DrawRectangle((Brush)GetValue(TrackProperty), null, new Rect(0, y, ActualWidth, h));
        dc.DrawRectangle((Brush)GetValue(FillProperty), null, new Rect(0, y, w, h));
        dc.Pop();
    }

    double Fraction(MouseEventArgs e) => ActualWidth <= 0 ? 0 : Math.Clamp(e.GetPosition(this).X / ActualWidth, 0, 1);

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (!IsSeekable) return;
        _dragging = true;
        _dragFraction = Fraction(e);
        CaptureMouse();
        Restyle();
        InvalidateVisual();
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!_dragging) return;
        _dragFraction = Fraction(e);
        InvalidateVisual();
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (!_dragging) return;
        _dragging = false;
        ReleaseMouseCapture();
        SeekRequested?.Invoke(Fraction(e));
        Restyle();
        e.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if (!_dragging) return; // capture lost mid-drag (Alt-Tab, panel closing): drop the drag without seeking
        _dragging = false;
        Restyle();
        InvalidateVisual();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        var step = e.Key switch { Key.Left or Key.Down => -0.02, Key.Right or Key.Up => 0.02, _ => 0 };
        if (step == 0 || !IsSeekable) return;
        SeekRequested?.Invoke(Math.Clamp(Progress + step, 0, 1));
        e.Handled = true;
    }

    void Restyle()
    {
        var active = IsSeekable && (IsMouseOver || _dragging);
        Cursor = IsSeekable ? Cursors.Hand : Cursors.Arrow;
        if (!Motion.Enabled || !IsLoaded) { Stop(); _thick.Set(active ? Held : Rest); InvalidateVisual(); return; }
        _thick.To(active ? Held : Rest, 0.25, 0.8);
        if (_running) return;
        _running = true;
        _last = default;
        CompositionTarget.Rendering += Frame;
    }

    void Frame(object? sender, EventArgs e)
    {
        var now = ((RenderingEventArgs)e).RenderingTime;
        if (now == _last) return;
        var dt = _last == default ? 1 / 60.0 : (now - _last).TotalSeconds;
        _last = now;
        _thick.Step(Math.Min(dt, 0.05), 0.01);
        if (_thick.Resting) Stop();
        InvalidateVisual();
    }

    void Stop()
    {
        if (!_running) return;
        _running = false;
        CompositionTarget.Rendering -= Frame;
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    sealed class Peer(SeekBar bar) : FrameworkElementAutomationPeer(bar), IRangeValueProvider
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Slider;
        protected override string GetNameCore() => L.T("media.position");
        public override object? GetPattern(PatternInterface p) => p == PatternInterface.RangeValue ? this : base.GetPattern(p);
        public double Value => bar.Progress * 100;
        public bool IsReadOnly => !bar.IsSeekable;
        public double Minimum => 0;
        public double Maximum => 100;
        public double SmallChange => 2;
        public double LargeChange => 10;
        public void SetValue(double value) => bar.SeekRequested?.Invoke(Math.Clamp(value / 100, 0, 1));
    }
}
