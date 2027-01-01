using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Bisel.Core;
using Bisel.Interop;

namespace Bisel.Shell;

/// <summary>
/// The overlay window. Fixed size (the panel, its ears and room for a spring to swing), top-center of the chosen monitor; transparent pixels let clicks through.
/// This file has the window itself: where it is, the keyboard, file drags, what shows in the pill. How it moves is in NotchWindow.Motion.cs, its glass in
/// NotchWindow.Liquid.cs. Nothing runs while it rests.
/// </summary>
public partial class NotchWindow : Window
{
    public const double WinW = 780, WinH = 440, PanelW = 720, PanelH = 380, PillH = 36, TuckH = 5, PanelR = Theme.PanelMetrics.Radius, MinPillW = 112;
    internal const double TabW = 44, TabMinW = 24, TabGap = 2;
    /// <summary>Header: what the date or the tab's name takes at least, and what the buttons on Home do, with a gap. The tabs get the rest.</summary>
    public const double TodayW = 115, ActionsW = 126 + 8;
    /// <summary>How wide a tab can be so that <paramref name="count"/> of them fit between the two.</summary>
    internal static double TabWidth(int count) => Math.Clamp(Math.Floor((PanelW - 24 - TodayW - ActionsW - 6 + TabGap) / Math.Max(1, count) - TabGap), TabMinW, TabW);

    nint _hwnd, _prevForeground;
    HwndSource _src = null!;
    bool _kb, _gameBar, _pillDirty, _pillExact;
    int _monitorIndex;
    double _offX, _offY, _gameH = 22, _gameOpacity = 0.7, _shift, _notchX;
    MonitorInfo _mon = new(0, default, true, 1);

    public NotchWindow()
    {
        InitializeComponent();
        Theme.ThemeManager.Cover(this);
        foreach (var part in new FrameworkElement[] { Surface, DropletHost })
        {
            part.MouseEnter += (_, _) => { Hovered(true); HoverEntered?.Invoke(); };
            part.MouseLeave += (_, _) => { Hovered(false); HoverLeft?.Invoke(); };
        }
        Surface.PreviewMouseLeftButtonDown += (_, _) => PressPill();
        // Bubbling KeyDown: an open ComboBox or menu gets Esc first.
        KeyDown += (_, e) => { if (e.Key == Key.Escape && !e.Handled) { EscPressed?.Invoke(); e.Handled = true; } };
        Deactivated += (_, _) => { if (_kb) { DisableKeyboard(); KeyboardFocusLost?.Invoke(); } };
        Surface.SizeChanged += (_, _) => { if (_gameBar) ClampShift(); };
        Root.SizeChanged += (_, _) => ClampShift();
        HookDrags(Surface, (enter, files) => FileDragOver?.Invoke(enter, files) == true);
    }

    /// <summary>OLE drag: mouse events are suspended during a drag, so the drag events stand in for hover. The preview (tunneling) events
    /// reach the surface even when a child (a drop screen tile) handles the drag, so hover keeping never depends on who takes it.
    /// A satellite's surface is hooked too: one drag crosses from window to window.</summary>
    internal void HookDrags(UIElement surface, Func<bool, string[], bool> over)
    {
        surface.PreviewDragEnter += (_, e) => OnDragAlive(e, enter: true, over);
        surface.PreviewDragOver += (_, e) => OnDragAlive(e, enter: false, over);
        surface.DragEnter += (_, e) => OnDragEffects(e);
        surface.DragOver += (_, e) => OnDragEffects(e);
        surface.DragLeave += (_, _) =>
        {
            DragLeft?.Invoke();
            // Leaving one child for another raises DragLeave too: the drag only ended if no drag event follows soon.
            _dragGone ??= NewDragGoneTimer();
            _dragGone.Stop();
            _dragGone.Start();
        };
        surface.AddHandler(DragDrop.DropEvent, new DragEventHandler((_, e) =>
        {
            _dragGone?.Stop();
            if (!e.Handled && e.Data.GetData(DataFormats.FileDrop) is string[] files)
            {
                e.Handled = true;
                if (_dragAccepted) FilesDropped?.Invoke(files);
            }
            DragEnded?.Invoke();
        }), handledEventsToo: true);
    }

    System.Windows.Threading.DispatcherTimer? _dragGone;
    bool _dragAccepted;

    System.Windows.Threading.DispatcherTimer NewDragGoneTimer()
    {
        var t = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(150) };
        t.Tick += (_, _) => { t.Stop(); DragEnded?.Invoke(); };
        return t;
    }

    public nint Hwnd => _hwnd;
    public HwndSource Source => _src;
    public bool IsGameBar => _gameBar;
    public bool HasKeyboard => _kb;
    public nint MonitorHandle { get; private set; }

    public event Action? HoverEntered, HoverLeft, EscPressed, KeyboardFocusLost, DragLeft;
    /// <summary>File drag over the surface (any element): true on an enter, and the dragged paths (empty when the source does not say).
    /// The handler returns whether a drop on an element that does not take it itself goes to <see cref="FilesDropped"/>.</summary>
    public event Func<bool, string[], bool>? FileDragOver;
    public event Action<string[]>? FilesDropped;
    /// <summary>The drag left the window (after a short debounce), was cancelled, or dropped.</summary>
    public event Action? DragEnded;
    /// <summary>The drop screen's place: over the header and the tabs.</summary>
    public Grid DropLayer => DropHost;

    /// <summary>Hides the header and the tabs (laid out, not rendered or announced) while the drop screen covers them.</summary>
    public void CoverPanel(bool cover)
    {
        foreach (UIElement child in PanelLayer.Children)
            if (child != DropHost) child.Visibility = cover ? Visibility.Hidden : Visibility.Visible;
    }

    void OnDragAlive(DragEventArgs e, bool enter, Func<bool, string[], bool> over)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
        _dragGone?.Stop();
        var files = e.Data.GetData(DataFormats.FileDrop) as string[] ?? [];
        _dragAccepted = over(enter, files);
    }

    void OnDragEffects(DragEventArgs e)
    {
        if (e.Handled) return;
        e.Effects = _dragAccepted && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy | DragDropEffects.Link : DragDropEffects.None;
        e.Handled = true;
    }

    /// <summary>Creates the HWND (without showing) and applies the extended styles. Call once, before Show().</summary>
    public void InitHandle()
    {
        _hwnd = new WindowInteropHelper(this).EnsureHandle();
        _src = HwndSource.FromHwnd(_hwnd)!;
        _src.AddHook(WndProc);
        // WS_EX_LAYERED comes from AllowsTransparency; topmost is applied through SetWindowPos (Topmost="True").
        SetExStyle(Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE, 0);
        InitLiquid();
    }

    void SetExStyle(long add, long remove)
    {
        var s = Native.GetWindowLongPtr(_hwnd, Native.GWL_EXSTYLE);
        Native.SetWindowLongPtr(_hwnd, Native.GWL_EXSTYLE, (nint)((s | add) & ~remove));
    }

    nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        switch (msg)
        {
            case Native.WM_DPICHANGED:
            case Native.WM_DISPLAYCHANGE:
                _refresh = default;
                // WPF applies its own suggested rect first; re-anchor afterwards.
                Dispatcher.BeginInvoke(DispatcherPriority.Send, () =>
                {
                    if (msg == Native.WM_DISPLAYCHANGE) DisplaysChanged?.Invoke();
                    if (msg == Native.WM_DISPLAYCHANGE) LiquidDisplaysChanged();
                    Reposition();
                    ReassertTopmost();
                });
                break;
            case Native.WM_MOUSEACTIVATE when !_kb:
                handled = true;
                return 3; // MA_NOACTIVATE
        }
        return 0;
    }

    public void ReassertTopmost() =>
        Native.SetWindowPos(_hwnd, Native.HWND_TOPMOST, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);

    /// <summary>Re-reads the chosen monitor, then anchors the window on it (see <see cref="Place"/>).</summary>
    public void Reposition()
    {
        _mon = ActiveDisplay?.Invoke() ?? Monitors.Get(_monitorIndex);
        MonitorHandle = _mon.Handle;
        Place();
        if (_reported is not { } was || was.Handle != _mon.Handle || !was.Bounds.Equals(_mon.Bounds) || was.Scale != _mon.Scale)
        {
            _refresh = default; // another display can have another rate
            _reported = _mon;
            MonitorChanged?.Invoke();
        }
    }

    MonitorInfo? _reported;

    /// <summary>The window is on another display now, or its display changed size or scale.</summary>
    internal event Action? MonitorChanged;

    /// <summary>
    /// Anchors the fixed-size window at the top of the monitor (full monitor bounds, physical pixels), centered plus the
    /// sideways offset: the game bar's offsets in game bar mode, the notch offset otherwise. Whatever the monitor edge
    /// prevents is applied as a shift of the surface inside the window, so the pill and the bar can reach the corners.
    /// </summary>
    void Place()
    {
        var m = _mon;
        var s = m.Scale;
        int w = (int)Math.Round(WinW * s), h = (int)Math.Round(WinH * s);
        double ox = _gameBar ? _offX : _notchX, oy = _gameBar ? _offY : 0;
        var center = m.Bounds.Left + m.Bounds.Width / 2.0 + ox * s;
        var x = Math.Clamp((int)Math.Round(center - w / 2.0), m.Bounds.Left, Math.Max(m.Bounds.Left, m.Bounds.Right - w));
        var y = m.Bounds.Top + Math.Clamp((int)Math.Round(oy * s), 0, Math.Max(0, m.Bounds.Height - (int)Math.Round(_gameH * s)));
        _shift = (center - (x + w / 2.0)) / s;
        ClampShift();
        if (Offscreen) { x = -20000; y = 0; }
        Native.SetWindowPos(_hwnd, Native.HWND_TOPMOST, x, y, w, h, Native.SWP_NOACTIVATE);
    }

    /// <summary>The open panel gets less room than the pill, so it stays on screen wherever the pill was.</summary>
    void ClampShift()
    {
        SurfaceShift.X = Fit(_shift, (_gameBar ? Surface.ActualWidth : Surface.Width) * SurfaceSquash.ScaleX);
        Paint();
    }

    static double Fit(double shift, double width) { var room = Math.Max(0, (WinW - width) / 2); return Math.Clamp(shift, -room, room); }

    /// <summary>The surface's settled rectangle in window DIPs, as the pill or as the open panel, whichever is shown now.</summary>
    internal Rect SettledFrame(bool open)
    {
        double w = open ? PanelW : _pillTo, h = open ? PanelH : _tuck.Goal > 0.5 ? TuckH : PillH;
        return new Rect((Root.ActualWidth - w) / 2 + Fit(_shift, w), Gap(open ? 1 : 0), w, h);
    }

    // ---------- all displays (AllDisplays) ----------

    /// <summary>The display to use instead of the chosen monitor, when there is one.</summary>
    internal Func<MonitorInfo?>? ActiveDisplay { get; set; }
    /// <summary>Displays came, went or were rearranged; raised before the window is placed again.</summary>
    internal event Action? DisplaysChanged;
    internal double PillWidth => _pillTo;
    internal bool IsCloaked { get; private set; }
    /// <summary>Out of sight and without input, but still drawn.</summary>
    internal void Cloak(bool on) { IsCloaked = on; Native.Cloak(_hwnd, on); _liquidHost?.Cloak(on); if (!on && _liquid is null) UpdateLiquid(); else RunLiquid(); }

    /// <summary>Moves the window to the active display as the collapsed pill, without motion. <paramref name="keepPanel"/> leaves the panel
    /// in place but transparent, so it keeps its focus and state for the open that follows.</summary>
    internal void MoveCollapsed(double pillWidth, bool keepPanel)
    {
        PanelLayer.BeginAnimation(OpacityProperty, null);
        PillLayer.BeginAnimation(OpacityProperty, null);
        _pillTo = pillWidth;
        _pillW.Set(pillWidth);
        Jump(open: false);
        PanelLayer.Visibility = keepPanel ? Visibility.Visible : Visibility.Collapsed;
        // Another scale: move first, so the size Windows suggests for it is the right one (with both at once it scales the new size again).
        _mon = ActiveDisplay?.Invoke() ?? Monitors.Get(_monitorIndex);
        if (_mon.Scale != VisualTreeHelper.GetDpi(this).DpiScaleX)
        {
            Native.SetWindowPos(_hwnd, 0, _mon.Bounds.Left, _mon.Bounds.Top, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
            if (!keepPanel) WarmUpPanel(); // its layout at the new scale must not eat the open animation
        }
        Reposition();
    }

    public void SetMonitor(int index) { _monitorIndex = index; Reposition(); }

    // ---------- sideways offset (NotchNudge) ----------

    /// <summary>Monitor scale (physical pixels per DIP).</summary>
    public double Scale => _mon.Scale;

    /// <summary>The monitor's full bounds, in physical pixels.</summary>
    internal RECT MonitorBounds => _mon.Bounds;

    /// <summary>Horizontal center of the monitor, in physical pixels.</summary>
    public double CenterPx => _mon.Bounds.Left + _mon.Bounds.Width / 2.0;

    /// <summary>The farthest the collapsed pill can go from the monitor center, in DIPs.</summary>
    public double MaxNotchX => Math.Max(0, (_mon.Bounds.Width / _mon.Scale - _pillTo) / 2);

    /// <summary>Moves the notch sideways (DIPs from the monitor center; beyond <see cref="MaxNotchX"/> means flush with that edge).
    /// <paramref name="squash"/> stretches the pill horizontally (1 = none).</summary>
    public void SetNotchX(double x, double squash = 1)
    {
        _notchX = x;
        SurfaceSquash.ScaleX = squash;
        SurfaceSquash.ScaleY = 1 / squash;
        if (!_gameBar) { Place(); Paint(); }
    }

    /// <summary>True when the pointer is over the pill/panel right now (asks the OS: WPF hover state is stale after a drag).</summary>
    public bool IsPointerOver()
    {
        if (!Native.GetCursorPos(out var pt) || !IsVisible) return false;
        var p = Surface.PointFromScreen(new Point(pt.X, pt.Y));
        return p.X >= 0 && p.Y >= 0 && p.X < Surface.ActualWidth && p.Y < Surface.ActualHeight;
    }

    // ---------- keyboard focus (WS_EX_NOACTIVATE toggle) ----------

    /// <summary>Makes the window activatable and takes the foreground so text input and Esc work.</summary>
    public void EnableKeyboard()
    {
        if (_kb) return;
        _kb = true;
        var fg = Native.GetForegroundWindow();
        _prevForeground = fg == _hwnd ? 0 : fg;
        SetExStyle(0, Native.WS_EX_NOACTIVATE);
        Native.SetForegroundWindow(_hwnd);
        Activate();
    }

    /// <summary>Back to non-activating. If we still own the foreground, hand it back to the app that had it.</summary>
    public void DisableKeyboard()
    {
        if (!_kb) return;
        _kb = false;
        SetExStyle(Native.WS_EX_NOACTIVATE, 0);
        if (_prevForeground != 0 && Native.GetForegroundWindow() == _hwnd && Native.IsWindowVisible(_prevForeground))
            Native.SetForegroundWindow(_prevForeground);
        _prevForeground = 0;
    }

    public void SetClickThrough(bool on)
    {
        if (on) SetExStyle(Native.WS_EX_TRANSPARENT, 0);
        else SetExStyle(0, Native.WS_EX_TRANSPARENT);
    }

    // ---------- pill sizing ----------

    double MeasurePill() => MeasurePill(PillLayer);

    internal static double MeasurePill(UIElement layer)
    {
        layer.Measure(new Size(double.PositiveInfinity, PillH));
        return Math.Min(Math.Ceiling(layer.DesiredSize.Width / 4) * 4, WinW - 40);
    }

    /// <summary>Call once after the DataContext is set.</summary>
    public void InitPill()
    {
        _pillTo = MeasurePill();
        _pillW.Set(_pillTo);
        Apply();
    }

    /// <summary>What is in the pill changed: re-measure once (coalesced) and let it grow or shrink, with hysteresis so a digit never moves it.
    /// <paramref name="exact"/> skips the hysteresis (the peek ended: back to the content's own width).</summary>
    public void InvalidatePill(bool exact = false)
    {
        _pillExact |= exact;
        if (_pillDirty || _gameBar) return;
        _pillDirty = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            _pillDirty = false;
            if (_gameBar || _open) return;
            var w = MeasurePill();
            if (w > _pillTo || w < _pillTo - 24 || (_pillExact && w != _pillTo)) { SetPillWidth(w); PillResized?.Invoke(); }
            _pillExact = false;
        });
    }

    UIElement PillContent => _detailed ? PillStrip : ActivityHost;
    bool _detailed;

    /// <summary>What the pill shows: every segment, or only what is going on.</summary>
    internal void SetDetailed(bool on)
    {
        _detailed = on;
        if (PeekStrip.Visibility != Visibility.Visible)
        {
            PillStrip.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
            ActivityHost.Visibility = on ? Visibility.Collapsed : Visibility.Visible;
        }
        InvalidatePill(exact: true);
    }

    /// <summary>Shows one line in place of the pill's content (<paramref name="content"/> set), or the content again (null).</summary>
    public void ShowPeek(PeekContent? content)
    {
        var on = content is not null;
        var was = PeekStrip.Visibility == Visibility.Visible;
        if (on)
        {
            PeekLine.Show(content!, appearing: !was);
            if (!was)
            {
                // Always a bit wider than the pill was, however full it is, so the change catches the eye.
                PeekStrip.MinWidth = PeekWidth(_pillTo);
                FadeIn(PeekStrip, 220);
            }
        }
        PeekStrip.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        PillContent.Visibility = on ? Visibility.Collapsed : Visibility.Visible;
        if (!on && was) FadeIn(PillContent, 220);
        InvalidatePill(exact: !on);
        UpdateTuck(); // a peek shows at full height, then the pill tucks again
        UpdateDroplet();
    }

    internal static double PeekWidth(double pill) => Math.Clamp(pill + 48, 200, PanelW - 60);

    /// <summary>Lays out the hidden panel (every tab, see ShellController) once so no open or tab switch pays a first layout pass.</summary>
    public void WarmUpPanel()
    {
        if (_open || _running) return;
        PanelLayer.Visibility = Visibility.Visible;
        PanelLayer.Opacity = 1;
        PanelLayer.Measure(new Size(PanelW, PanelH));
        PanelLayer.Arrange(new Rect(0, 0, PanelW, PanelH));
        TakeGhost();
        PanelLayer.Opacity = 0;
        PanelLayer.Visibility = Visibility.Collapsed;
    }

    /// <summary>The pill changed width while collapsed.</summary>
    internal event Action? PillResized;

    // ---------- game bar ----------

    public void EnterGameBar()
    {
        _gameBar = true;
        Jump(open: false);
        PanelLayer.Visibility = PillLayer.Visibility = Visibility.Collapsed;
        GameBarHost.Visibility = Visibility.Visible;
        UpdateDroplet();
        UpdateLiquid(); // a game is on: no capture, and the game bar stays black
        ApplyGameLayout();
    }

    public void ExitGameBar()
    {
        _gameBar = false;
        GameBarHost.Visibility = Visibility.Collapsed;
        PillLayer.Visibility = Visibility.Visible;
        Surface.ClearValue(ClipProperty);
        _pillTo = MeasurePill();
        _pillW.Set(_pillTo);
        Fade(1);
        Apply();
        UpdateDroplet();
        UpdateLiquid();
        Reposition();
    }

    public void SetGameBarView(UIElement? view) { GameBarHost.Content = view; }

    public void SetGameBarLayout(double height, double opacity, double offX, double offY)
    {
        _gameH = Math.Max(12, height); _gameOpacity = Math.Clamp(opacity, 0.1, 1); _offX = offX; _offY = offY;
        if (_gameBar) ApplyGameLayout();
    }

    void ApplyGameLayout()
    {
        Surface.Width = double.NaN;
        Surface.Height = _gameH;
        Surface.ClearValue(ClipProperty);
        SurfaceShift.Y = 0;
        Fade(_gameOpacity);
        Reposition();
    }

    void Fade(double to)
    {
        var from = Root.Opacity;
        Root.Opacity = to;
        if (Math.Abs(from - to) > 0.01)
            Root.BeginAnimation(OpacityProperty, new DoubleAnimation(from, to, Motion.Fade(150)) { FillBehavior = FillBehavior.Stop });
    }

    /// <summary>Fades an element in from transparent: <paramref name="ms"/> with motion, 120 ms with reduced motion.</summary>
    static void FadeIn(UIElement e, int ms) => e.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, Motion.Fade(ms)) { FillBehavior = FillBehavior.Stop });

    // ---------- snapshot support (dev tool, see Snapshot.cs) ----------

    /// <summary>Snapshot mode: keep the window off every monitor (a smoke run brings it back for its checks, then calls <see cref="Reposition"/>).</summary>
    internal bool Offscreen { get; set; }
    internal FrameworkElement RootElement => Root;
    /// <summary>Something of the notch is moving (the debug channel waits for it).</summary>
    internal bool IsAnimating => _running;
}
