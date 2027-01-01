using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Bisel.Core;
using Bisel.Theme;

namespace Bisel.Shell;

/// <summary>
/// How the notch moves. Everything that moves is a <see cref="Spring"/>: opening and closing (the width leads, the height follows), the pill's own width, the
/// tuck into a thin line, the nod under the pointer, the ink that melts into glass, the second activity that drips off the pill, and the tab capsule. A spring
/// can be sent somewhere else at any moment and keeps its speed, so every movement can be turned around halfway.
/// One hook on WPF's frames steps them all, and it exists only while one of them moves. Per frame the outline, two opacities and one shift change; content is
/// never measured again.
/// </summary>
public partial class NotchWindow
{
    Spring _wide, _tall, _pillW = new(200), _tuck, _hover, _ink = new(1), _drop, _tab;
    double _pillTo = 200;
    bool _open, _running, _tuckWanted, _over;
    TimeSpan _lastFrame, _refresh;
    SolidColorBrush? _beat;
    Border? _beatDot;
    DispatcherTimer? _ghostTimer;
    NotchForm _form;

    /// <summary>Grows out of the screen's edge, or floats under it.</summary>
    internal NotchForm Form { get => _form; set { if (_form == value) return; _form = value; Apply(); } }

    static double Lerp(double a, double b, double t) => a + (b - a) * t;
    static double Clamp01(double v) => Math.Clamp(v, 0, 1);
    /// <summary>0 before <paramref name="from"/>, 1 after <paramref name="to"/>, and no corner at either.</summary>
    static double Between(double v, double from, double to) { var t = Clamp01((v - from) / (to - from)); return t * t * (3 - 2 * t); }

    /// <summary>The open panel's corners; config.json of the glass may choose others.</summary>
    internal static double OpenRadius { get; set; } = PanelR;

    /// <summary>The corners of the pill, of the panel and of the thin line, and the ears, for both forms. <paramref name="tall"/>: 0 collapsed, 1 open.</summary>
    internal static (double Radius, double Ear) Corners(NotchForm form, double height, double tall, double tuck)
    {
        var pill = form == NotchForm.Island ? PillH / 2 : 14;
        var radius = Lerp(Lerp(pill, TuckH / 2, tuck), OpenRadius, Clamp01(tall));
        var ear = form == NotchForm.Island ? 0 : Lerp(Lerp(7, 2, tuck), 14, Clamp01(tall));
        return (Math.Min(radius, form == NotchForm.Island ? height / 2 : height - ear), ear);
    }

    /// <summary>How far an island floats under the screen's edge.</summary>
    double Gap(double tall) => _form == NotchForm.Island && !_gameBar ? Lerp(6, 8, Clamp01(tall)) * (1 - Clamp01(_tuck.Value)) : 0;

    // ---------- open and close ----------

    public void SetOpen(bool open, bool animate = true)
    {
        if (_gameBar) return;
        _open = open;
        if (open) PanelLayer.Visibility = Visibility.Visible;
        else
        {
            PillLayer.Visibility = Visibility.Visible;
            _pillTo = MeasurePill();
            _pillW.Set(_pillTo);
        }
        UpdateDroplet();
        // A keyboard shortcut opens and closes at once; reduced motion snaps the shape and fades in what arrives.
        if (!animate || Motion.Instant || !Motion.Enabled)
        {
            Jump(open);
            // A reduced-motion fade still running from the other direction must not outlast an instant change.
            PanelLayer.BeginAnimation(OpacityProperty, null); PillLayer.BeginAnimation(OpacityProperty, null);
            if (animate && !Motion.Instant) FadeIn(open ? PanelLayer : PillLayer, 120);
            UpdateInk();
            return;
        }
        if (open) { _wide.To(1, 0.40, 0.80); _tall.To(1, 0.46, 0.84); }
        else { _wide.To(0, 0.34, 0.94); _tall.To(0, 0.32, 0.96); }
        _hover.To(0, 0.3, 1);
        UpdateInk();
        SyncLiquid(); // it follows from the first frame on
        Go();
    }

    /// <summary>Stands open or closed at once.</summary>
    void Jump(bool open)
    {
        _open = open;
        _wide.Set(open ? 1 : 0);
        _tall.Set(open ? 1 : 0);
        _hover.Set(0);
        if (!open) _pillW.Set(_pillTo);
        Apply();
        Rested();
    }

    /// <summary>The pointer is over the collapsed pill: it leans toward it a little, before anything opens.</summary>
    void Hovered(bool over)
    {
        _over = over;
        if (_open || _gameBar || !Motion.Enabled || _tuckWanted) return;
        _hover.To(over ? 1 : 0, 0.32, 0.68);
        if (over) WarmLiquid();
        Go();
    }

    void PressPill()
    {
        if (_open || _gameBar || !Motion.Enabled) return;
        _hover.To(_over ? 1 : 0, 0.32, 0.6);
        _hover.Kick(-14);
        Go();
    }

    void SetPillWidth(double w)
    {
        _pillTo = w;
        if (!Motion.Enabled || !IsVisible) { _pillW.Set(w); Apply(); return; }
        _pillW.To(w, 0.42, 0.78);
        Go();
    }

    // ---------- the thin line ----------

    /// <summary>The pill is tucked into a line (it may still show at full height for a peek).</summary>
    internal bool Tucked => _tuckWanted;

    /// <summary>Tucks the pill into a thin line at the top edge, or brings it back.</summary>
    internal void SetTucked(bool on)
    {
        if (_tuckWanted == on) return;
        _tuckWanted = on;
        UpdateTuck();
        UpdateDroplet();
    }

    void UpdateTuck()
    {
        var to = _tuckWanted && PeekStrip.Visibility != Visibility.Visible ? 1.0 : 0.0;
        if (_tuck.Goal == to) return;
        // Only the collapsed pill shows it: the open panel or the game bar just takes the new value for later.
        if (!Motion.Enabled || _tall.Value > 0 || _gameBar || !IsVisible) { _tuck.Set(to); Apply(); return; }
        _tuck.To(to, 0.34, to > 0 ? 1 : 0.8);
        Go();
    }

    // ---------- the second activity ----------

    bool _hasDroplet;

    /// <summary>Shows <paramref name="view"/> in a small round shape beside the pill, or nothing (null).</summary>
    internal void SetDroplet(UIElement? view)
    {
        _hasDroplet = view is not null;
        if (view is not null && (DropletHost.Children.Count == 0 || DropletHost.Children[0] != view)) { DropletHost.Children.Clear(); DropletHost.Children.Add(view); }
        UpdateDroplet();
    }

    void UpdateDroplet()
    {
        var on = _hasDroplet && !_open && !_gameBar && !_tuckWanted && !_detailed && PeekStrip.Visibility != Visibility.Visible;
        if (_drop.Goal == (on ? 1 : 0)) return;
        if (on) DropletHost.Visibility = Visibility.Visible;
        if (!Motion.Enabled || !IsVisible) { _drop.Set(on ? 1 : 0); Apply(); Rested(); return; }
        _drop.To(on ? 1 : 0, on ? 0.5 : 0.26, on ? 0.72 : 1);
        Go();
    }

    // ---------- ink and glass ----------

    /// <summary>The glass shows, not the ink.</summary>
    bool IsClear => _liquidUp && (_material == NotchMaterial.Glass || (_material == NotchMaterial.Melt && _open));

    /// <summary>Black turns into glass once there is a picture under it, and back to black on the way to the screen's edge.</summary>
    void UpdateInk()
    {
        var clear = IsClear;
        var to = clear ? 0.0 : 1.0;
        if (_ink.Goal == to) return;
        if (!Motion.Enabled || Motion.Instant) { _ink.Set(to); Paint(); return; }
        _ink.To(to, clear ? 0.55 : 0.18, 1);
        Go();
    }

    // ---------- the tab capsule ----------

    public void MoveTabIndicator(int index, bool animate) => MoveTabIndicator(index * (TabW + TabGap), animate);

    public void MoveTabIndicator(double x, bool animate)
    {
        if (animate && Motion.Enabled && _open) { _tab.To(x, 0.34, 0.78); Go(); }
        else { _tab.Set(x); TabIndicatorShift.X = x; }
    }

    // ---------- frames ----------

    /// <summary>Time between two refreshes of the display the window is on. Read when an animation first needs it, and again after the window or Windows changed displays.</summary>
    TimeSpan Refresh => _refresh > TimeSpan.Zero ? _refresh : _refresh = Monitors.RefreshOf(_hwnd);

    void Go()
    {
        if (_running) return;
        _running = true;
        _lastFrame = default;
        CompositionTarget.Rendering += OnFrame;
    }

    void OnFrame(object? s, EventArgs e)
    {
        var rt = ((RenderingEventArgs)e).RenderingTime;
        Beat();
        if (rt == _lastFrame) return; // the event comes several times per frame for a layered window
        // The first layout of what arrives can take several refreshes. The movement goes on from there instead of jumping over them.
        var most = Math.Max(2 * Refresh.TotalSeconds, 0.034);
        var by = _lastFrame == default ? Refresh.TotalSeconds : Math.Clamp((rt - _lastFrame).TotalSeconds, 0, most);
        _lastFrame = rt;
        FollowLiquid(rt);
        _wide.Step(by, 0.0008); _tall.Step(by, 0.0008); _tuck.Step(by, 0.004); _hover.Step(by, 0.02); _ink.Step(by, 0.004); _drop.Step(by, 0.01);
        _pillW.Step(by, 0.3); _tab.Step(by, 0.3);
        Apply();
        if (_wide.Resting && _tall.Resting && _tuck.Resting && _hover.Resting && _ink.Resting && _drop.Resting && _pillW.Resting && _tab.Resting) { Stop(); Rested(); }
    }

    void Stop()
    {
        if (!_running) return;
        _running = false;
        CompositionTarget.Rendering -= OnFrame;
        StopBeat();
    }

    /// <summary>Everything stands: what does not show any more is taken out of the picture.</summary>
    void Rested()
    {
        if (_drop.Value < 0.01) DropletHost.Visibility = Visibility.Collapsed;
        if (_gameBar) return;
        if (_open) PillLayer.Visibility = Visibility.Collapsed;
        else
        {
            PanelLayer.Visibility = Visibility.Collapsed;
            if (PeekStrip.Visibility == Visibility.Visible) InvalidatePill(); // a peek that began during the close: re-measure was skipped
        }
        Ghost.Visibility = Visibility.Collapsed;
        RestLiquid();
        if (_open) TakeGhostSoon();
    }

    /// <summary>Puts everything where the springs are.</summary>
    void Apply()
    {
        if (_gameBar) { Paint(); return; }
        double tall = _tall.Value, t = Clamp01(tall), tuck = _tuck.Value, nod = _hover.Value * (1 - t) * (1 - tuck);
        var low = Math.Max(2, Lerp(PillH, TuckH, tuck) + 2.5 * nod);
        Surface.Width = Math.Clamp(Lerp(_pillW.Value + 12 * nod, PanelW, _wide.Value), 8, WinW - 32);
        Surface.Height = Math.Clamp(Lerp(low, PanelH, tall), 2, WinH - 12);
        SurfaceShift.Y = Gap(tall);

        PillLayer.Opacity = (1 - Between(t, 0, 0.26)) * (1 - Clamp01(tuck));
        PillScale.ScaleX = PillScale.ScaleY = 1 + 0.10 * t + 0.03 * nod;
        // The panel is soft color first and sharp only near the end.
        if (PanelLayer.Visibility == Visibility.Visible)
        {
            var sharp = Between(t, 0.55, 0.96);
            PanelLayer.Opacity = sharp;
            PanelShift.Y = (1 - sharp) * -6;
            var soft = Ghost.Source is null ? 0 : Between(t, 0.12, 0.5) * (1 - Between(t, 0.72, 1));
            Ghost.Opacity = soft;
            Ghost.Visibility = soft > 0.01 ? Visibility.Visible : Visibility.Collapsed;
        }
        TabIndicatorShift.X = _tab.Value;
        ClampShift();
    }

    /// <summary>The outline for what the surface is now, drawn, and handed to the glass.</summary>
    void Paint()
    {
        double w = _gameBar ? Surface.ActualWidth : Surface.Width, h = _gameBar ? _gameH : Surface.Height, room = Root.ActualWidth > 0 ? Root.ActualWidth : WinW;
        if (double.IsNaN(w) || w <= 0) return;
        var wide = w * SurfaceSquash.ScaleX;
        var box = new Rect((room - wide) / 2 + SurfaceShift.X, SurfaceShift.Y, wide, h * SurfaceSquash.ScaleY);
        Contour outline;
        if (_gameBar) outline = _offY > 0 ? new(box, Math.Min(h / 2, 12), 0) : new(box, Math.Min(h / 2, 12), Math.Min(6, h / 4));
        else
        {
            var (radius, ear) = Corners(_form, h, _tall.Value, Clamp01(_tuck.Value));
            outline = new(box, radius, ear);
            Surface.Clip = new Contour(new Rect(0, 0, w, h), radius, ear).Build(ears: false);
        }
        Contour? drop = null;
        double join = 0;
        if (_drop.Value > 0.01 && !_gameBar)
        {
            // It leaves the pill from inside its end, small, and grows on the way out.
            var size = 30 * Math.Min(1.06, 0.4 + 0.6 * _drop.Value);
            var middle = new Point(box.Right + Lerp(-16, 21, _drop.Value), box.Top + PillH / 2);
            // On the way out it hangs on to the pill by a neck that thins and lets go; at rest the two are further apart than they reach.
            join = 16 - 11 * Between(_drop.Value, 0.55, 0.95);
            drop = new(new Rect(middle.X - size / 2, middle.Y - size / 2, size, size), size / 2, 0);
            DropletShift.X = middle.X - room / 2;
            DropletShift.Y = middle.Y - 15;
            DropletHost.Opacity = Between(_drop.Value, 0.5, 1);
        }
        Body.Show(outline, drop, join, _ink.Value, _gameBar ? 0 : Between(_tall.Value, 0.2, 0.8));
        SyncLiquid();
    }

    // ---------- the panel before it is sharp ----------

    void TakeGhostSoon()
    {
        if (_ghostTimer is null)
        {
            _ghostTimer = new DispatcherTimer(DispatcherPriority.ApplicationIdle, Dispatcher) { Interval = TimeSpan.FromMilliseconds(500) };
            _ghostTimer.Tick += (_, _) => { _ghostTimer.Stop(); if (_open && !_running) TakeGhost(); };
        }
        _ghostTimer.Stop();
        _ghostTimer.Start();
    }

    /// <summary>A picture of the panel a tenth of its size, blurred once more. Stretched over the panel it is a heavy blur that costs nothing per frame.</summary>
    void TakeGhost()
    {
        if (!Motion.Enabled) return;
        try
        {
            const int w = 72, h = 38;
            var small = new RenderTargetBitmap(w, h, 9.6, 9.6, PixelFormats.Pbgra32);
            small.Render(PanelLayer);
            var from = new byte[w * h * 4];
            small.CopyPixels(from, w * 4, 0);
            for (var pass = 0; pass < 2; pass++) from = Soft(from, w, h);
            var soft = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, from, w * 4);
            soft.Freeze();
            Ghost.Source = soft;
        }
        catch (Exception ex) { Log.Warn("The panel's soft picture failed", ex); }
    }

    static byte[] Soft(byte[] from, int w, int h)
    {
        var to = new byte[from.Length];
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
                for (var c = 0; c < 4; c++)
                {
                    int sum = 0, all = 0;
                    for (var dy = -1; dy <= 1; dy++)
                        for (var dx = -1; dx <= 1; dx++)
                        {
                            int px = x + dx, py = y + dy;
                            if (px < 0 || py < 0 || px >= w || py >= h) continue;
                            var weight = (2 - Math.Abs(dx)) * (2 - Math.Abs(dy));
                            sum += weight * from[(py * w + px) * 4 + c];
                            all += weight;
                        }
                    to[(y * w + x) * 4 + c] = (byte)(sum / all);
                }
        return to;
    }

    // ---------- the beat ----------

    /// <summary>One pixel under the bezel changes with every frame of a movement, by an alpha of 1 in 255. A frame of WPF's without any visible change
    /// (a card that updates while the panel is still clear) is not shown, and WPF then waits for a timer of its own instead of the display: a stop of two or
    /// three refreshes right at the start.</summary>
    void Beat()
    {
        if (_beat is null)
        {
            _beat = new SolidColorBrush();
            Root.Children.Add(_beatDot = new Border { Width = 1, Height = 1, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false, Background = _beat });
        }
        _beat.Color = Color.FromArgb((byte)(_beat.Color.A == 1 ? 2 : 1), 0, 0, 0);
    }

    void StopBeat()
    {
        if (_beat is null) return;
        Root.Children.Remove(_beatDot);
        (_beat, _beatDot) = (null, null);
    }
}
