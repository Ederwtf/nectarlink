using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Bisel.Core;
using Bisel.Interop;
using Bisel.Modules;
using Bisel.Theme;

namespace Bisel.Shell;

/// <summary>
/// The collapsed pill on one display : the same content and peek as the notch window, no panel. There is one
/// per display, and the one on the active display is parked: cloaked under the notch window, kept drawn, so the two can trade places between two
/// frames.
/// </summary>
internal sealed class Satellite : Window
{
    // The window follows the content in steps, so a changing digit never resizes it. A multiple of 16 DIPs lands on whole pixels at every scale.
    const double Step = 64;

    /// <summary>Sideways offset from the display's center, like <see cref="NotchWindow.SetNotchX"/>.</summary>
    static readonly DependencyProperty XProperty = DependencyProperty.Register(nameof(X), typeof(double), typeof(Satellite), new(0.0, (d, e) =>
    {
        var satellite = (Satellite)d;
        satellite.Place();
    }));

    /// <summary>0 = the pill, 1 = the tucked line, like the notch window's.</summary>
    static readonly DependencyProperty TuckProperty = DependencyProperty.Register("Tuck", typeof(double), typeof(Satellite), new(0.0, (d, _) => ((Satellite)d).ApplyTuck()));

    readonly NotchWindow _main;
    readonly NotchBody _body = new();
    readonly ActivityPill _activity;
    readonly Grid _root = new();
    readonly SegmentStrips _strips;
    readonly StackPanel _pill = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(18, 0, 18, 0), VerticalAlignment = VerticalAlignment.Center };
    readonly Grid _pillLayer = new() { Height = NotchWindow.PillH, MinWidth = NotchWindow.MinPillW, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top };
    readonly TranslateTransform _surfaceShift = new();
    readonly Fling _fling = new();
    nint _hwnd;
    NotchForm _form;
    bool _detailed;
    bool _dirty, _exact, _armed, _dragging;
    DoubleAnimation? _slide, _tucking;
    double _width, _grabPx, _grabX, _velocity;
    int _number;
    Border? _peek;
    PeekLine? _peekLine;

    public Satellite(NotchWindow main, MonitorInfo display, Registry<SegmentDescriptor> segments, WindowsPresentationSettings presentation, PillStates states)
    {
        _main = main;
        Display = display;
        CaptureExclusion.Cover(this);
        ThemeManager.Cover(this);
        Title = "Bisel pill";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = ShowActivated = false;
        Topmost = UseLayoutRounding = SnapsToDevicePixels = true;
        ResizeMode = ResizeMode.NoResize;
        SetResourceReference(FontFamilyProperty, "UiFont");
        FontSize = main.FontSize;
        SetResourceReference(ForegroundProperty, "TextPrimaryBrush");
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
        Typography.SetNumeralAlignment(this, FontNumeralAlignment.Tabular);

        Surface = new PressableBorder(() => Pressed?.Invoke(this))
        {
            Height = NotchWindow.PillH, VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center, ClipToBounds = true, AllowDrop = true,
            Background = Brushes.Transparent, Child = _pillLayer, RenderTransform = _surfaceShift,
        };
        AutomationProperties.SetName(Surface, "Bisel");
        _activity = new ActivityPill(states);
        _pillLayer.Children.Add(_activity);
        _pillLayer.Children.Add(_pill);
        Surface.MouseEnter += (_, _) => { if (_slide is null) Hovered?.Invoke(this, true); }; // the pill sliding under a resting pointer is not a hover
        Surface.MouseLeave += (_, _) => Hovered?.Invoke(this, false);
        Surface.MouseLeftButtonDown += OnDown;
        Surface.MouseMove += OnMove;
        Surface.MouseLeftButtonUp += (_, e) =>
        {
            if (!_armed) return;
            e.Handled = true;
            var dragged = _dragging;
            Surface.ReleaseMouseCapture(); // the drop runs from LostMouseCapture
            if (!dragged) Clicked?.Invoke(this);
        };
        Surface.LostMouseCapture += (_, _) => Release();
        _root.Children.Add(_body);
        _root.Children.Add(Surface);
        Content = _root;
        Surface.SizeChanged += (_, _) => Paint();
        _root.SizeChanged += (_, _) => Paint();

        _hwnd = new WindowInteropHelper(this).EnsureHandle();
        HwndSource.FromHwnd(_hwnd)!.AddHook(WndProc);
        Native.SetWindowLongPtr(_hwnd, Native.GWL_EXSTYLE, (nint)(Native.GetWindowLongPtr(_hwnd, Native.GWL_EXSTYLE) | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE));
        _strips = new SegmentStrips(segments, presentation, _pill);
        _pill.SizeChanged += (_, _) => Invalidate();
        _activity.Resized += () => Invalidate(exact: true);
        SetDetailed(false);
        SetWidth(NotchWindow.MeasurePill(_pillLayer), animate: false);
    }

    public Border Surface { get; }
    public MonitorInfo Display { get; private set; }
    /// <summary>1-based place among the connected displays; the AutomationId is <c>pill-n</c>.</summary>
    public int Number { get => _number; set { _number = value; AutomationProperties.SetAutomationId(Surface, $"pill-{value}"); } }
    /// <summary>The pill's settled width, in DIPs.</summary>
    public double PillWidth => _width;
    public double X { get => (double)GetValue(XProperty); set { _slide = null; SetValue(XProperty, value); BeginAnimation(XProperty, null); } }
    /// <summary>The app last in front on this display (NotchNudge): whose spot the pill keeps with a spot per app.</summary>
    public string App { get; set; } = "";
    /// <summary>Cloaked: out of sight, without input and not in the accessibility tree.</summary>
    public bool Parked { get; private set; }

    /// <summary>The pill is pressed or being dragged.</summary>
    public bool IsHeld => _armed;

    /// <summary>The pointer is over the pill or its glance strip (true), or left it.</summary>
    public event Action<Satellite, bool>? Hovered;
    public event Action<Satellite>? Clicked;
    /// <summary>Pressed by assistive technology.</summary>
    public event Action<Satellite>? Pressed;
    /// <summary>The pill is pressed or dragged (true), or no longer.</summary>
    public event Action<bool>? Held;
    /// <summary>The pill was dragged to this spot, or double-clicked (0).</summary>
    public event Action<Satellite, double>? Dropped;

    nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        switch (msg)
        {
            case Native.WM_DPICHANGED: // WPF applies its own suggested rect first; re-anchor afterwards.
                Dispatcher.BeginInvoke(DispatcherPriority.Send, () => Place(Monitors.Find(Display.Device) ?? Display));
                break;
            case Native.WM_MOUSEACTIVATE:
                handled = true;
                return 3; // MA_NOACTIVATE
        }
        return 0;
    }

    /// <summary>Hides or shows the pill between two frames; it stays drawn while parked.</summary>
    public void Park(bool on)
    {
        if (on == Parked) return;
        Parked = on;
        Native.Cloak(_hwnd, on);
        UIElementAutomationPeer.FromElement(this)?.ResetChildrenCache();
    }

    public void Place(MonitorInfo display) { Display = display; Place(); }

    /// <summary>Anchors the window at the top of its display, around the pill and the glance strip, just under the notch window.</summary>
    public void Place()
    {
        if (_hwnd == 0) return;
        var (b, s) = (Display.Bounds, Display.Scale);
        var width = Math.Ceiling((Math.Max(_width, Surface.ActualWidth) + 40) / Step) * Step; // the ears, and room for a peek to begin in
        int w = (int)Math.Round(width * s), h = (int)Math.Round((NotchWindow.PillH + 8) * s);
        var center = b.Left + b.Width / 2.0 + X * s;
        var x = Math.Clamp((int)Math.Round(center - w / 2.0), b.Left, Math.Max(b.Left, b.Right - w));
        var shift = (center - (x + w / 2.0)) / s;
        var room = Math.Max(0, (width - _width) / 2);
        _surfaceShift.X = Math.Clamp(shift, -room, room);
        Native.SetWindowPos(_hwnd, _main.Hwnd, _main.Offscreen ? -20000 : x, b.Top, w, h, Native.SWP_NOACTIVATE);
        Paint();
    }

    /// <summary>The same form and content as the notch window's.</summary>
    public void Wear(NotchForm form, bool detailed)
    {
        _form = form;
        SetDetailed(detailed);
        Paint();
    }

    void SetDetailed(bool on)
    {
        _detailed = on;
        var peeking = _peek?.Visibility == Visibility.Visible;
        _pill.Visibility = on && !peeking ? Visibility.Visible : Visibility.Collapsed;
        _activity.Visibility = !on && !peeking ? Visibility.Visible : Visibility.Collapsed;
        Invalidate(exact: true);
    }

    void Paint()
    {
        if (_root.ActualWidth == 0) return;
        double w = Surface.ActualWidth, h = Surface.Height, tuck = (double)GetValue(TuckProperty);
        if (w <= 0) return;
        var (radius, ear) = NotchWindow.Corners(_form, h, 0, tuck);
        _surfaceShift.Y = _form == NotchForm.Island ? 6 * (1 - tuck) : 0;
        _body.Show(new Contour(new Rect((_root.ActualWidth - w) / 2 + _surfaceShift.X, _surfaceShift.Y, w, h), radius, ear), null, 0, 1, 0);
    }

    /// <summary>The content changed: re-measure once (coalesced), with the notch window's hysteresis.</summary>
    void Invalidate(bool exact = false)
    {
        _exact |= exact;
        if (_dirty) return;
        _dirty = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            _dirty = false;
            var w = NotchWindow.MeasurePill(_pillLayer);
            if (w > _width || w < _width - 24 || (_exact && w != _width)) SetWidth(w, animate: true);
            else Place();
            _exact = false;
        });
    }

    void SetWidth(double w, bool animate)
    {
        var from = Surface.ActualWidth;
        _width = w;
        Surface.Width = w;
        Surface.BeginAnimation(WidthProperty, null);
        if (animate && Motion.Enabled && from > 0 && Math.Abs(from - w) > 1)
        {
            var grow = new DoubleAnimation(from, w, TimeSpan.FromMilliseconds(200)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }, FillBehavior = FillBehavior.Stop };
            grow.Completed += (_, _) => Place(); // the window keeps the wider size until the pill settled
            Surface.BeginAnimation(WidthProperty, grow);
        }
        Place();
    }

    /// <summary>Shows one line in place of the segments, or the segments again (null), like <see cref="NotchWindow.ShowPeek"/>.</summary>
    public void ShowPeek(PeekContent? content)
    {
        if (content is null && _peek is null) return;
        if (_peek is null)
        {
            _peekLine = new PeekLine();
            Typography.SetNumeralAlignment(_peekLine, FontNumeralAlignment.Tabular);
            _peek = new Border { Margin = new Thickness(20, 0, 20, 0), VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed, Child = _peekLine };
            _pillLayer.Children.Add(_peek);
        }
        if (content is not null)
        {
            var appearing = _peek.Visibility != Visibility.Visible;
            _peekLine!.Show(content, appearing);
            if (appearing)
            {
                _peek.MinWidth = NotchWindow.PeekWidth(_width);
                _peek.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, Motion.Fade(180)) { FillBehavior = FillBehavior.Stop });
            }
        }
        _peek.Visibility = content is not null ? Visibility.Visible : Visibility.Collapsed;
        SetDetailed(_detailed);
        UpdateTuck(); // a peek shows at full height, then the pill tucks again
    }

    // ---------- tucked line ----------

    public bool Tucked { get; private set; }

    /// <summary>Tucks the pill into the thin line, or brings it back.</summary>
    public void SetTucked(bool on)
    {
        if (Tucked == on) return;
        Tucked = on;
        UpdateTuck();
    }

    double _tuckTo;

    void UpdateTuck()
    {
        var to = Tucked && _peek?.Visibility != Visibility.Visible ? 1.0 : 0.0;
        if (_tuckTo == to) return;
        _tuckTo = to;
        var from = (double)GetValue(TuckProperty);
        if (!Motion.Enabled || Parked || !IsVisible)
        {
            _tucking = null;
            SetValue(TuckProperty, to);
            BeginAnimation(TuckProperty, null);
            return;
        }
        // As in Glide: the end value is set when the tween completes.
        var tuck = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(220)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        tuck.Completed += (_, _) =>
        {
            if (_tucking != tuck) return;
            _tucking = null;
            SetValue(TuckProperty, to);
            BeginAnimation(TuckProperty, null);
        };
        _tucking = tuck;
        BeginAnimation(TuckProperty, tuck);
    }

    void ApplyTuck()
    {
        var tuck = (double)GetValue(TuckProperty);
        Surface.Height = NotchWindow.PillH + (NotchWindow.TuckH - NotchWindow.PillH) * tuck;
        _pillLayer.Opacity = 1 - tuck;
        Paint();
    }

    /// <summary>Applies the presentation settings again (Settings, Features).</summary>
    public void Sync() => _strips.Sync();

    // ---------- dragging sideways (see NotchNudge) ----------

    /// <summary>The farthest the pill can go from the display's center, in DIPs.</summary>
    double MaxX => Math.Max(0, (Display.Bounds.Width / Display.Scale - _width) / 2);

    void OnDown(object s, MouseButtonEventArgs e)
    {
        if (e.Handled || !Native.GetCursorPos(out var p)) return;
        e.Handled = true;
        if (e.ClickCount == 2) { Dropped?.Invoke(this, 0); return; }
        _armed = true;
        _grabPx = p.X;
        _grabX = Math.Clamp(X, -MaxX, MaxX);
        Held?.Invoke(true); // no dwell opening under a pressed button
        Surface.CaptureMouse();
    }

    void OnMove(object s, MouseEventArgs e)
    {
        if (!_armed || !Native.GetCursorPos(out var p)) return;
        var dx = (p.X - _grabPx) / Display.Scale;
        if (!_dragging)
        {
            if (Math.Abs(dx) < NotchNudge.Slop) return;
            _dragging = true;
            _fling.Clear();
        }
        X = Math.Clamp(_grabX + dx, -MaxX, MaxX);
        _velocity = _fling.Add(X);
    }

    void Release()
    {
        if (!_armed) return;
        _armed = false;
        Held?.Invoke(false);
        if (!_dragging) return;
        _dragging = false;
        Dropped?.Invoke(this, NotchNudge.Land(X, _velocity, MaxX));
    }

    /// <summary>Slides the pill to <paramref name="x"/> (beyond the farthest spot means flush with that edge).</summary>
    public void Glide(double x)
    {
        var (from, to) = (Math.Clamp(X, -MaxX, MaxX), Math.Clamp(x, -MaxX, MaxX));
        if (!Motion.Enabled || Parked || Math.Abs(from - to) < 1) { X = x; return; }
        // The end spot is set when the slide completes: until its first tick WPF shows the value underneath.
        var slide = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(250)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        slide.Completed += (_, _) => { if (_slide == slide) X = x; };
        _slide = slide;
        BeginAnimation(XProperty, slide);
    }

    protected override void OnClosed(EventArgs e)
    {
        _hwnd = 0;
        _strips.Dispose();
        _activity.Dispose();
        base.OnClosed(e);
    }

    // ---------- accessibility ----------

    protected override AutomationPeer OnCreateAutomationPeer() => new WindowPeer(this);

    sealed class WindowPeer(Satellite owner) : WindowAutomationPeer(owner)
    {
        protected override bool IsControlElementCore() => !owner.Parked && base.IsControlElementCore();
        protected override bool IsContentElementCore() => !owner.Parked && base.IsContentElementCore();
        protected override List<AutomationPeer>? GetChildrenCore() => owner.Parked ? null : base.GetChildrenCore();
    }

    /// <summary>A border that assistive technology can press.</summary>
    sealed class PressableBorder(Action press) : Border
    {
        protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

        sealed class Peer(PressableBorder owner) : FrameworkElementAutomationPeer(owner), IInvokeProvider
        {
            public override object? GetPattern(PatternInterface pattern) => pattern == PatternInterface.Invoke ? this : base.GetPattern(pattern);
            protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;
            public void Invoke() => owner.Press();
        }

        void Press() => Dispatcher.BeginInvoke(press);
    }
}
