using System.Numerics;
using System.Runtime.InteropServices;
using Bisel.Interop;
using Bisel.Theme.Liquid;

namespace Bisel.Tests;

/// <summary>The running glass: its own thread and its own decisions, over a made-up display that counts what is asked of it.</summary>
static unsafe class LoopChecks
{
    internal sealed class Desk : ILiquidSource
    {
        readonly Direct3D _d3d; readonly Action _arrived;
        ComPointer? _texture, _view;
        volatile uint[] _pixels;
        /// <summary>What the display shows when the capture begins, by how many there were.</summary>
        public static Func<int, uint[]>? First;
        volatile bool _news = true;
        public static Desk? Now; public static int Opened, Closed;
        public volatile int Taken;

        public Desk(Direct3D d3d, LiquidDisplay display, Action arrived) { (_d3d, Display, _arrived) = (d3d, display, arrived); Now = this; var count = Interlocked.Increment(ref Opened); _pixels = First?.Invoke(count) ?? Filled(0xFF336699); arrived(); }
        public static uint[] Filled(uint c) { var p = new uint[Scenes.W * Scenes.H]; Array.Fill(p, c); return p; }

        public LiquidDisplay Display { get; }
        public int Width => Scenes.W;
        public int Height => Scenes.H;
        public float White => 0;
        public ComPointer? View => _view;
        public bool HasNews => _news;
        public bool Ended => false;
        public DirtyAreas Dirty { get; } = new(Scenes.W, Scenes.H);
        public bool Slow { get; set; }

        public bool Take()
        {
            _news = false;
            _view?.Dispose(); _texture?.Dispose();
            fixed (uint* p = _pixels) _texture = _d3d.CreateTexture(Scenes.W, Scenes.H, Direct3D.Bgra8, target: false, p, Scenes.W * 4);
            _view = _d3d.CreateView(_texture);
            Taken++;
            return true;
        }

        /// <summary>The display shows something else in an area (or says so and does not).</summary>
        public void Paint(int x, int y, int w, int h, uint? color)
        {
            if (color is { } c)
            {
                var next = (uint[])_pixels.Clone();
                for (var j = y; j < y + h; j++) Array.Fill(next, c, j * Scenes.W + x, w);
                _pixels = next;
            }
            lock (Dirty) { Dirty.Clear(); Dirty.Add(x, y, w, h); }
            _news = true;
            _arrived();
        }

        public void Dispose() { _view?.Dispose(); _texture?.Dispose(); Interlocked.Increment(ref Closed); }
    }

    internal sealed class Paper(Direct3D d3d) : ILiquidSink
    {
        public static int Cleared;
        public void Draw(LiquidFrame frame, Action<ComPointer> draw)
        {
            using var t = d3d.CreateTexture(frame.Width, frame.Height, Direct3D.Bgra8);
            using var target = d3d.CreateTarget(t);
            draw(target);
        }
        public void Clear() => Interlocked.Increment(ref Cleared);
        public void Dispose() { }
    }

    /// <param name="captures">How many times it may start: one more means that it broke and began again, which would hide what is checked.</param>
    static void With(Action<LiquidGlass> run, int captures = 1)
    {
        var (open, sink) = (LiquidGlass.Open, LiquidGlass.Sink);
        LiquidGlass.Open = (d3d, display, _, arrived, _) => new Desk(d3d, display, arrived);
        LiquidGlass.Sink = (d3d, _) => new Paper(d3d);
        (Desk.Opened, Desk.Closed, Desk.Now) = (0, 0, null);
        string? wrong = null;
        try
        {
            using var glass = new LiquidGlass(0, [], (_, code, _) => wrong = code ?? wrong, (_, _) => { });
            glass.Move(Frame(), new LiquidDisplay(1, new RECT { Right = Scenes.W, Bottom = Scenes.H }, "", 0));
            glass.Run(true);
            Until(() => glass.Drawn > 0 || wrong is not null, "the first picture");
            Expect.That(wrong is null, $"it stopped: {wrong}");
            Settle(glass);
            run(glass);
            Expect.That(wrong is null, $"it stopped: {wrong}");
            Expect.Same(captures, Desk.Opened, "starts");
        }
        finally { (LiquidGlass.Open, LiquidGlass.Sink) = (open, sink); }
    }

    static LiquidFrame Frame(double? drop = null, bool eco = false) => Scenes.Collapsed(LiquidLook.Standard with { Eco = eco }, drop);
    static readonly LiquidDisplay Display = new(1, new RECT { Right = Scenes.W, Bottom = Scenes.H }, "", 0);

    static void Until(Func<bool> so, string what)
    {
        for (var i = 0; i < 1000; i++) { if (so()) return; Thread.Sleep(10); }
        throw new InvalidOperationException($"{what} did not come");
    }

    static void Settle(LiquidGlass glass) { for (int last = -1, i = 0; i < 50 && last != glass.Drawn; i++) { last = glass.Drawn; Thread.Sleep(80); } }

    [Check("a still display draws nothing, however long it stands")]
    static void Still() => With(glass =>
    {
        var (drawn, taken) = (glass.Drawn, Desk.Now!.Taken);
        Thread.Sleep(700);
        glass.Move(Frame(), Display); // the same shape again
        Thread.Sleep(100);
        Expect.Same(drawn, glass.Drawn, "pictures drawn");
        Expect.Same(taken, Desk.Now.Taken, "pictures taken");
    });

    [Check("a change elsewhere on the display is not even looked at; one behind the glass is drawn once")]
    static void Dirty() => With(glass =>
    {
        Desk.Now!.Paint(300, 5, 40, 20, null); // Windows says something changed and nothing did: compared, and sure again from here on
        Thread.Sleep(80);
        var (drawn, compared) = (glass.Drawn, glass.Compared);
        for (var i = 0; i < 6; i++) { Desk.Now.Paint(20, 300 + i, 200, 60, 0xFFFF0000 + (uint)i * 40); Thread.Sleep(30); }
        Expect.Same(drawn, glass.Drawn, "drawn for something far below");
        Expect.Same(compared, glass.Compared, "compared for something far below");
        Desk.Now.Paint(340, 8, 60, 16, 0xFFFFFFFF);
        Until(() => glass.Drawn > drawn, "the change behind the pill");
        Settle(glass);
        Expect.Same(drawn + 1, glass.Drawn, "drawn for one change");
    });

    [Check("no feedback: a picture that only shows the glass itself asks for no other")]
    static void Feedback() => With(glass =>
    {
        // Every picture the glass puts up makes Windows report the display as changed there. The capture leaves the notch out, so what it holds is the same.
        void Echo(LiquidFrame _) => Desk.Now?.Paint(280, 0, 220, 40, null);
        LiquidGlass.Shown = Echo;
        try
        {
            var drawn = glass.Drawn;
            Desk.Now!.Paint(340, 8, 60, 16, 0xFF00FF00);
            Until(() => glass.Drawn > drawn, "the change");
            Thread.Sleep(700);
            Expect.Same(drawn + 1, glass.Drawn, "pictures after one change");
        }
        finally { LiquidGlass.Shown = null; }
    });

    [Check("while something fills the screen there is no capture and no picture, and after it there is")]
    static void Pause() => With(glass =>
    {
        glass.Run(false); // what NotchWindow does while Covered
        Until(() => Desk.Closed == 1, "the end of the capture");
        var drawn = glass.Drawn;
        for (var i = 0; i < 10; i++) { glass.Move(Frame(i / 10.0), Display); Thread.Sleep(10); }
        Expect.Same(drawn, glass.Drawn, "drawn while it rests");
        Expect.Same(1, Desk.Opened, "captures");
        glass.Run(true);
        Until(() => glass.Drawn > drawn, "the picture after it");
        Expect.Same(2, Desk.Opened, "captures");
    }, captures: 2);

    [Check("a busy display is followed at most 60 times a second, and 30 with eco")]
    static void Rate() => With(glass =>
    {
        int Busy(bool eco)
        {
            glass.Move(Frame(eco: eco), Display);
            Settle(glass);
            var from = glass.Drawn;
            var until = Environment.TickCount64 + 1000;
            for (uint c = 0; Environment.TickCount64 < until; c += 0x050301) { Desk.Now!.Paint(340, 8, 60, 16, 0xFF000000 | c & 0xFFFFFF); Thread.Sleep(3); }
            return glass.Drawn - from;
        }
        var (full, eco) = (Busy(false), Busy(true));
        Console.WriteLine($"      {full} pictures in a second, {eco} with eco");
        Expect.That(full is > 5 and <= 68, $"{full} pictures in a second");
        Expect.That(eco is > 5 and <= 32, $"{eco} pictures in a second with eco");
    });

    [Check("a new shader redraws the standing glass once")]
    static void Reload() => With(glass =>
    {
        try
        {
            var drawn = glass.Drawn;
            Expect.That(LiquidCode.Use(LiquidCode.Source + "\n// again\n") is null, "the shader");
            Until(() => glass.Drawn > drawn, "the picture with the new shader");
            Settle(glass);
            Expect.Same(drawn + 1, glass.Drawn, "pictures");
        }
        finally { LiquidCode.Use(null); }
    });
}
