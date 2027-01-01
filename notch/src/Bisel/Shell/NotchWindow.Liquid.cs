using System.Text.Json.Nodes;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Bisel.Core;
using Bisel.Interop;
using Bisel.Theme;
using Bisel.Theme.Liquid;

namespace Bisel.Shell;

/// <summary>
/// The glass under the notch. It lives in <see cref="Theme.Liquid.LiquidHost"/>, a window straight under this one, and follows the outline in the frames that
/// already change it. With the material Melt the display is captured only while the notch is open or about to be: at rest there is no capture, no picture and no
/// frame, and the notch shows in screenshots like any window. With Black nothing here runs at all. Wherever the glass cannot be there, the ink stays.
/// </summary>
public partial class NotchWindow
{
    const int WM_WINDOWPOSCHANGED = 0x47, SWP_NOSIZE = 1, SWP_NOMOVE = 2;

    LiquidGlass? _liquid;
    LiquidHost? _liquidHost;
    HwndSourceHook? _liquidHook;
    NotchMaterial _material = NotchMaterial.Black;
    LiquidLook _look = LiquidLook.Standard;
    bool _liquidUp, _liquidHides, _liquidLight;
    string? _liquidFailed;
    int _displayChanges;
    bool _covered;
    bool _follows, _shapeChanges;
    TimeSpan _followed, _atRest;
    int _frames;
    (LiquidFrame, LiquidDisplay)? _laidOut;

    /// <summary>Snapshots, smoke runs and measurements never capture the screen, whatever is asked for.</summary>
    internal bool LiquidForbidden { get; init; }

    /// <summary>What the notch is made of. Choosing it again tries again after a failure.</summary>
    internal NotchMaterial Material
    {
        get => _material;
        set
        {
            if (_material == value) return;
            (_material, _liquidFailed) = (value, null);
            CalmLiquid();
            UpdateLiquid();
        }
    }

    /// <summary>How clear the glass is, and whether it turns light over a light background.</summary>
    internal LiquidLook Look { get => _look; set { if (_look == value) return; _look = value; if (_liquid is not null) PlaceLiquid(); } }

    /// <summary>Makes the glass's window and starts the glass. Checks put failures here.</summary>
    internal static Func<nint, LiquidHost> MakeLiquidHost = above => new LiquidHost(above);
    internal static Func<nint, IReadOnlyList<nint>, Action<bool, string?, CancellationToken>, Action<bool, CancellationToken>, LiquidGlass> MakeLiquid = (hwnd, unseen, report, toned) => new LiquidGlass(hwnd, unseen, report, toned);

    /// <summary>The window of the glass, while there is one (for checks).</summary>
    internal LiquidHost? LiquidHost => _liquidHost;
    internal LiquidGlass? Liquid => _liquid;
    /// <summary>The glass is light, and what is on it dark (for checks).</summary>
    internal bool IsLiquidLight => _liquidLight;

    void InitLiquid()
    {
        ThemeManager.WindowsChanged += UpdateLiquid;
        // The material is chosen before the window shows, when there is nothing to capture for yet: what it asks for starts now, once the window stands.
        IsVisibleChanged += (_, _) => { if (IsVisible && _liquid is null) Dispatcher.BeginInvoke(DispatcherPriority.Loaded, UpdateLiquid); else RunLiquid(); };
        GlassRelief.Changed += SyncLiquid;
        Closed += (_, _) =>
        {
            ThemeManager.WindowsChanged -= UpdateLiquid;
            GlassRelief.Changed -= SyncLiquid;
            _material = NotchMaterial.Black;
            CalmLiquid();
            DropLiquid(closing: true);
            _liquidLook?.Stop();
        };
    }

    /// <summary>Why the glass does not show, or null: the first reason that holds, in the order of the contract.</summary>
    internal string? LiquidBlocked()
    {
        if (_material == NotchMaterial.Black) return "off";
        if (!ScreenCapture.OsSupported) return "os";
        if (LiquidForbidden) return "diagnostic";
        if (_liquidFailed is { } code) return code;
        if (ThemeManager.TransparencyIsOff) return "transparency";
        if (ThemeManager.ContrastIsOn) return "contrast";
        return _gameBar ? "game-bar" : null;
    }

    /// <summary>Starts or ends the glass: after a change of the setting, the style or Windows' colors, and on entering or leaving the game bar.</summary>
    void UpdateLiquid()
    {
        if (_hwnd == 0) return;
        var reason = LiquidBlocked();
        if (reason is not null) DropLiquid(closing: false);
        else if (_liquid is null && NeedsLiquid)
        {
            try { StartLiquid(); }
            catch (Exception ex)
            {
                Log.Warn($"Liquid glass could not start (0x{ex.HResult:X8})");
                _liquidFailed = reason = "failed";
                DropLiquid(closing: false);
                RetryLiquid();
            }
        }
        else RunLiquid();
        LiquidStatus.Current.State = reason ?? (_covered ? "covered" : _liquidUp ? "on" : _liquid is null ? "ready" : "starting");
        UpdateInk();
    }

    /// <summary>Something fills the notch's display: a game, a video, a presentation. Nothing is captured and nothing drawn until it goes, whether or not the notch
    /// becomes the game bar; it stands in ink meanwhile.</summary>
    internal bool Covered
    {
        get => _covered;
        set
        {
            if (_covered == value) return;
            _covered = value;
            Log.Info(value ? "Liquid glass rests: something fills the display" : "Liquid glass may go on");
            UpdateLiquid();
        }
    }

    /// <summary>For the debug channel: with nothing moving behind the notch, two answers a while apart hold the same numbers.</summary>
    internal JsonObject GlassState(string? problem) => new()
    {
        ["state"] = LiquidStatus.Current.State, ["pictures"] = _liquid?.Drawn ?? 0, ["looks"] = _liquid?.Compared ?? 0, ["eco"] = _look.Eco, ["shader"] = _liquid is null ? 0 : LiquidCode.Current.Version, ["problem"] = problem, ["ink"] = Math.Round(Body.Ink, 3),
    };

    /// <summary>The outline may have other corners now.</summary>
    internal void Reshape() { if (_hwnd != 0 && !_running) Apply(); }

    /// <summary>There is something for the glass to show, or there will be in a moment.</summary>
    bool NeedsLiquid => IsVisible && !IsCloaked && !_covered && (_material == NotchMaterial.Glass || (_material == NotchMaterial.Melt && (_open || _over || _tall.Value > 0)));

    /// <summary>The pointer came over the pill, so the panel may open in a moment: the first picture is ready by then.</summary>
    void WarmLiquid() { if (_material == NotchMaterial.Melt) UpdateLiquid(); }

    /// <summary>Everything stands. Black again and nobody near: the capture ends.</summary>
    void RestLiquid()
    {
        if (_material != NotchMaterial.Melt) return;
        if (NeedsLiquid) { if (_liquid is null) UpdateLiquid(); return; }
        RunLiquid();
    }

    /// <summary>Windows changed its displays: the capture starts over, and a failure may have been the old arrangement's.</summary>
    void LiquidDisplaysChanged()
    {
        _displayChanges++;
        _liquidBlind = 0;
        if (_liquidFailed != "failed") return;
        _liquidFailed = null;
        CalmLiquid();
        UpdateLiquid();
    }

    /// <summary>How long after a failure the glass is tried again, and after the next ones. Right after signing in, or waking up, the graphics card or Windows'
    /// capture may not be there yet. After the last one it stays off until something changes, so a PC that cannot do it is left alone.</summary>
    internal static TimeSpan[] LiquidAgain = [TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(60)];
    /// <summary>The failure is one that time may mend, and not Windows' or the user's no.</summary>
    bool MayPass => _liquidFailed is "failed" or "exclusion";
    DispatcherTimer? _liquidAgain;
    int _liquidTries;
    long _liquidUpAt;

    void RetryLiquid()
    {
        _liquidAgain?.Stop();
        // It was up for a good while: this is another failure, with all its tries. One that comes and goes uses them up.
        if (_liquidUpAt > 0 && Environment.TickCount64 - _liquidUpAt > 60_000) (_liquidTries, _liquidUpAt) = (0, 0);
        if (!MayPass || _liquidTries >= LiquidAgain.Length) return;
        var wait = LiquidAgain[_liquidTries++];
        Log.Info($"Liquid glass is tried again in {wait.TotalSeconds:0} s");
        _liquidAgain = new DispatcherTimer(wait, DispatcherPriority.Background, (_, _) =>
        {
            _liquidAgain!.Stop();
            if (!MayPass) return;
            _liquidFailed = null;
            UpdateLiquid();
        }, Dispatcher);
    }

    /// <summary>It is asked for anew: the next failure has all its tries.</summary>
    void CalmLiquid() { _liquidAgain?.Stop(); (_liquidTries, _liquidBlind) = (0, 0); }

    /// <summary>How long after the glass came up it is looked at, and then again after each look. Right after signing in it once stayed black until the material was
    /// chosen again, and nothing had reported an error. Three looks, then it is left alone.</summary>
    internal static TimeSpan[] LiquidLooks = [TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(40)];
    DispatcherTimer? _liquidLook;
    /// <summary>The next look, how often the glass began again because it was blind, and how many looks the log has told of.</summary>
    int _liquidLooks, _liquidBlind, _liquidSaid;

    void LookLater()
    {
        _liquidLook?.Stop();
        if (_liquidLooks >= LiquidLooks.Length) return;
        _liquidLook = new DispatcherTimer(LiquidLooks[_liquidLooks++], DispatcherPriority.Background, (_, _) => { _liquidLook!.Stop(); LookAtLiquid(); }, Dispatcher);
    }

    /// <summary>Both layers are drawn once more, and the ink is where it belongs by now. Whether there is anything behind the glass, its own thread says.</summary>
    void LookAtLiquid()
    {
        if (!_liquidUp || _liquid is not { } glass) return; // the next time it comes up begins anew
        var ink = Math.Max(_ink.Value, Body.Ink);
        if (IsClear && ink > 0.05)
        {
            Log.Warn($"Liquid glass was still covered by ink ({ink:0.00})");
            _ink.Set(0);
            Paint();
        }
        Body.DrawAgain();
        glass.Look();
    }

    void LiquidSeen(LiquidSeen seen)
    {
        var fine = seen.Behind;
        // Black behind the notch alone is most likely a black window or wallpaper: beginning again once is enough to know.
        var again = !fine && _liquidBlind < (seen.Anywhere ? 1 : LiquidLooks.Length);
        if (!fine || _liquidSaid++ < LiquidLooks.Length)
        {
            var what = $"Liquid glass looked at: {(fine ? "fine" : seen.Anywhere ? "black behind the notch" : "the whole display is black")}{(again ? ", so it begins again" : "")}; "
                + $"{seen.Taken} pictures taken, {seen.Drawn} drawn, ink {Body.Ink:0.00}, {seen.Where}";
            if (fine || seen.Anywhere) Log.Info(what); else Log.Warn(what);
        }
        if (!again) { LookLater(); return; }
        // All of it: the window, the graphics device and the capture.
        _liquidBlind++;
        DropLiquid(closing: false);
        UpdateLiquid();
    }

    /// <summary>Every window of the notch leaves the screen's captures first. Then the glass's window, under this one, and its thread.</summary>
    void StartLiquid()
    {
        _liquidHides = true; // first, so that a failure anywhere below undoes it
        _liquidHost = MakeLiquidHost(_hwnd);
        _liquidHost.Cloak(IsCloaked);
        new WindowInteropHelper(this).Owner = _liquidHost.Hwnd;
        _liquidHook = (nint _, int msg, nint _, nint l, ref bool _) =>
        {
            if (msg != WM_WINDOWPOSCHANGED) return 0;
            // While the notch opens or closes, only another place or size (WINDOWPOS.flags): a mere change of order must not put a shape between two frames.
            if (!_running || (Marshal.ReadInt32(l, 2 * nint.Size + 16) & (SWP_NOSIZE | SWP_NOMOVE)) != (SWP_NOSIZE | SWP_NOMOVE)) PlaceLiquid();
            _liquidHost?.Follow(); // after that: on another display the old picture goes before its window does
            return 0;
        };
        _src.AddHook(_liquidHook);
        LiquidGlass? made = null;
        // A report takes its way through the dispatcher. By then the notch may have hidden or moved on, and the picture it tells of is gone.
        made = _liquid = MakeLiquid(_liquidHost.Hwnd, [_hwnd, _liquidHost.Hwnd], (up, code, turn) =>
            Dispatcher.BeginInvoke(() => { if (_liquid == made && (code is not null || !turn.IsCancellationRequested)) LiquidReported(up, code); }),
            (light, turn) => Dispatcher.BeginInvoke(() => { if (_liquid == made && !turn.IsCancellationRequested) LiquidToned(light); }));
        made.Seen = (seen, turn) => Dispatcher.BeginInvoke(() => { if (_liquid == made && !turn.IsCancellationRequested) LiquidSeen(seen); });
        RunLiquid();
    }

    void LiquidReported(bool up, string? code)
    {
        if (code is not null) { _liquidFailed = code; UpdateLiquid(); RetryLiquid(); return; }
        if (_liquidUp == up) return;
        if (up) _liquidUpAt = Environment.TickCount64;
        _liquidUp = up;
        _liquidHost!.Wanted = up;
        if (!up) _ink.Set(1); // at once: there is nothing under it
        UpdateInk();
        Paint();
        LiquidStatus.Current.State = up ? "on" : "starting";
        Log.Info($"Liquid glass {(up ? "on" : "waits")}");
        _liquidLook?.Stop();
        if (!up) return;
        _liquidLooks = _liquidBlind; // after beginning again the next look leaves it more time
        LookLater();
    }

    /// <summary>Takes the glass and its window away; this window gets its former owner back first and wears the style's dark colors again.</summary>
    void DropLiquid(bool closing)
    {
        if (!_liquidHides) return;
        try
        {
            _liquidUp = false;
            _ink.Set(1);
            Paint();
            LiquidToned(false);
            if (_liquidHook is not null) _src.RemoveHook(_liquidHook);
            _liquidHook = null;
            // WPF's own owner again. While the window closes, the host hands it back itself.
            if (!closing && _liquidHost is { } host && new WindowInteropHelper(this) is { } me && me.Owner == host.Hwnd) me.Owner = 0;
            _liquid?.Dispose();
            _liquidHost?.Dispose();
        }
        finally
        {
            (_liquid, _liquidHost) = (null, null);
            // Last: no capture runs any more, and the setting decides again.
            _liquidHides = false;
            CaptureExclusion.Require(false);
            StopFollowing();
        }
        Log.Info("Liquid glass off");
    }

    /// <summary>Captures only while the notch is there to see. Out of sight the picture goes at once: the notch comes back in the style's dark colors, until there is a new one.</summary>
    void RunLiquid()
    {
        if (_liquid is null) return;
        PlaceLiquid();
        var run = NeedsLiquid;
        if (run) CaptureExclusion.Require(true); // the notch leaves the picture before there is one
        _liquid.Run(run);
        if (run) return;
        LiquidReported(false, null);
        CaptureExclusion.Require(false);
    }

    /// <summary>The glass is light or dark now, so what is on it has to be the opposite.</summary>
    internal void LiquidToned(bool light)
    {
        if (_liquidLight == light) return;
        _liquidLight = light;
        ThemeManager.Turn(this, light);
    }

    /// <summary>A shape changes: <see cref="ClampShift"/> (each open or close frame, a size change, a placement) and the tuck's frames. The glass's window
    /// shows what is drawn at once. WPF lays this frame out first, and keeps two frames under way: the one it lays out now is on the display when it asks for
    /// the next but one. So the glass gets its shape then, in step with the content, and never one from between two layouts.</summary>
    void SyncLiquid()
    {
        if (_liquid is null) return;
        if (!IsVisible) { PlaceLiquid(); return; } // nothing to be in step with
        _shapeChanges = true;
        if (_follows) return;
        _follows = true;
        CompositionTarget.Rendering += OnFollow;
    }

    void OnFollow(object? s, EventArgs e) => FollowLiquid(((RenderingEventArgs)e).RenderingTime);

    /// <summary>WPF asks for its next frame. An animation calls this before it sets that one, as the shape of the last is gone then.</summary>
    void FollowLiquid(TimeSpan frame)
    {
        if (!_follows || frame == _followed) return;
        var waits = OneWaits(frame);
        _followed = frame;
        if (_laidOut is { } before) MoveLiquid(before);
        _laidOut = _shapeChanges ? LiquidHere() : null;
        _shapeChanges = false;
        if (!waits && _laidOut is { } last) { MoveLiquid(last); _laidOut = null; }
        if (_laidOut is null && !_running) StopFollowing();
    }

    void StopFollowing()
    {
        if (_follows) CompositionTarget.Rendering -= OnFollow;
        (_follows, _shapeChanges, _laidOut, _frames) = (false, false, null, 0);
    }

    /// <summary>Whether the frame before this one still waits to be shown. WPF's time for a frame is when it expects to show it: from rest simply now, then the
    /// display's next refresh, and a later one as soon as a frame waits. One does at the latest after a few frames, and from then on always.</summary>
    bool OneWaits(TimeSpan frame)
    {
        if (_frames > 3) return true;
        var ahead = frame - Stopwatch.GetElapsedTime(0);
        if (_frames++ == 0) _atRest = ahead;
        else if (ahead - _atRest > Refresh) _frames = 4;
        return _frames > 3;
    }

    /// <summary>Puts the glass onto the surface's and the glance strip's shapes as they were last laid out, without waiting for WPF.</summary>
    void PlaceLiquid()
    {
        if (LiquidHere() is not { } now) return;
        (_shapeChanges, _laidOut) = (false, null);
        MoveLiquid(now);
    }

    (LiquidFrame, LiquidDisplay)? LiquidHere() => _liquid is null || _mon.Handle == 0 || !Native.GetWindowRect(_hwnd, out var r) ? null
        : (LiquidNow(_look, VisualTreeHelper.GetDpi(this).DpiScaleX, r.Left - _mon.Bounds.Left, r.Top - _mon.Bounds.Top, r.Width, r.Height),
            new LiquidDisplay(_mon.Handle, _mon.Bounds, _mon.Device, _displayChanges));

    void MoveLiquid((LiquidFrame Frame, LiquidDisplay Display) to)
    {
        if (_liquid!.Move(to.Frame, to.Display)) LiquidReported(false, null); // on another display now
    }

    /// <summary>The glass for what this window shows now, layout and render transforms included.</summary>
    internal LiquidFrame LiquidNow(LiquidLook look, double scale, int left, int top, int width, int height)
    {
        // The scene is a list of primitives: the notch, the drop beside it, and the cards that ask to stand out.
        var pieces = new List<LiquidShape>(4) { LiquidOptics.Shape(Body.Contour, scale, look) };
        if (Body.Drip is { } d) pieces.Add(LiquidOptics.Shape(d, scale, look, Body.DripJoin));
        // A card comes and goes with the panel it is on. Until that shows, the panel is laid out at its full size already, past the notch's outline.
        var shows = _open || _tall.Value > 0 ? Clamp01(PanelLayer.Opacity) : 0;
        if (shows > 0) foreach (var (box, radius, raised) in GlassRelief.In(Root)) if (raised * shows > LiquidOptics.Flat) pieces.Add(LiquidOptics.Card(box, radius, raised * shows, scale, look));
        // Where the surface will rest, so opening asks about the whole panel at once; a tucked pill still counts as a pill.
        var rest = SettledFrame(_open);
        rest.Height = Math.Max(rest.Height, PillH);
        rest.Scale(scale, scale);
        return new LiquidFrame(left, top, width, height, scale, new LiquidPieces([.. pieces])) { Judged = rest, Look = look };
    }
}
