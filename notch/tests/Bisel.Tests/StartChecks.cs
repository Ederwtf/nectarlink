using System.Windows;
using System.Windows.Threading;
using Bisel.Core;
using Bisel.Shell;
using Bisel.Theme.Liquid;

namespace Bisel.Tests;

/// <summary>The real notch window as it starts, over a made-up display.</summary>
static class StartChecks
{
    [Check("glass that was chosen before is there from the start, without touching anything")]
    static void FromTheStart() => With(opens: 0, window =>
    {
        window.Show();
        window.Reposition();
        Wait(() => LiquidStatus.Current.State == "on", "the glass");
        window.Hide();
        Wait(() => LoopChecks.Desk.Closed == LoopChecks.Desk.Opened, "the end of the capture");
        window.Show();
        Wait(() => LiquidStatus.Current.State == "on", "the glass, back in sight");
    });

    [Check("a graphics card that is not ready yet is asked again later, and not for ever")]
    static void AskedAgain()
    {
        var again = NotchWindow.LiquidAgain;
        NotchWindow.LiquidAgain = [TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(50)];
        try
        {
            // Three in a row are one failure: the first time nothing works, the second time it does.
            With(opens: 4, window =>
            {
                window.Show();
                window.Reposition();
                Wait(() => LiquidStatus.Current.State == "on", "the glass, late");
            });
            With(opens: int.MaxValue, window =>
            {
                window.Show();
                window.Reposition();
                Wait(() => _asked == 9, "every try");
                Wait(() => LiquidStatus.Current.State == "failed", "the end of it");
                var until = Environment.TickCount64 + 600;
                Wait(() => Environment.TickCount64 > until, "a while");
                Expect.Same(9, _asked, "tries after the last one");
            });
        }
        finally { NotchWindow.LiquidAgain = again; }
    }

    [Check("glass that came up black begins again by itself, and not for ever")]
    static void Blind()
    {
        var looks = NotchWindow.LiquidLooks;
        NotchWindow.LiquidLooks = [TimeSpan.FromMilliseconds(60), TimeSpan.FromMilliseconds(60), TimeSpan.FromMilliseconds(60)];
        static uint[] Night(int _) => LoopChecks.Desk.Filled(0xFF000000);
        try
        {
            // The first capture gives black pictures, the next one real ones.
            Opens(2, n => n == 1 ? Night(n) : LoopChecks.Desk.Filled(0xFF336699), "one blind capture");
            // A display that is black, or asleep: every try, and then it is left alone.
            Opens(4, Night, "a black display");
            // Black behind the notch alone: a window or a wallpaper.
            Opens(2, _ => { var p = LoopChecks.Desk.Filled(0xFF336699); Array.Clear(p, 0, Scenes.W * 200); return p; }, "a black window behind it");
            // And one that is as it should be.
            Opens(1, _ => LoopChecks.Desk.Filled(0xFF336699), "a display");
        }
        finally { (NotchWindow.LiquidLooks, LoopChecks.Desk.First) = (looks, null); }

        static void Opens(int times, Func<int, uint[]> first, string what) => With(opens: 0, window =>
        {
            LoopChecks.Desk.First = first;
            window.Show();
            window.Reposition();
            Wait(() => LoopChecks.Desk.Opened == times && LiquidStatus.Current.State == "on", $"{what}: the glass");
            var until = Environment.TickCount64 + 900;
            Wait(() => Environment.TickCount64 > until, "a while");
            Expect.Same(times, LoopChecks.Desk.Opened, $"{what}: captures");
            Expect.Same("on", LiquidStatus.Current.State, what);
            Expect.That(window.Body.Ink < 0.01, $"{what}: ink {window.Body.Ink:0.00} over the glass");
        });
    }

    [Check("ink that stayed over the glass goes")]
    static void Covered()
    {
        var looks = NotchWindow.LiquidLooks;
        NotchWindow.LiquidLooks = [TimeSpan.FromMilliseconds(1500)];
        try
        {
            With(opens: 0, window =>
            {
                window.Show();
                window.Reposition();
                Wait(() => LiquidStatus.Current.State == "on" && window.Body.Ink < 0.01, "the glass");
                window.Body.Show(window.Body.Contour, null, 0, 1, 0); // black again, and nobody knows
                Wait(() => window.Body.Ink < 0.01, "the glass without its ink");
            });
        }
        finally { NotchWindow.LiquidLooks = looks; }
    }

    static volatile int _asked;

    /// <param name="opens">How many captures fail before one works.</param>
    static void With(int opens, Action<NotchWindow> run)
    {
        if (Application.Current is null) new App().InitializeComponent(); // the notch wears its styles
        var (open, sink) = (LiquidGlass.Open, LiquidGlass.Sink);
        _asked = 0;
        LiquidGlass.Open = (d3d, display, _, arrived, _) => ++_asked <= opens ? throw new InvalidOperationException("not ready") : new LoopChecks.Desk(d3d, display, arrived);
        LiquidGlass.Sink = (d3d, _) => new LoopChecks.Paper(d3d);
        (LoopChecks.Desk.Opened, LoopChecks.Desk.Closed) = (0, 0);
        var window = new NotchWindow();
        try
        {
            window.InitHandle();
            window.Material = NotchMaterial.Glass; // as ShellController does: before the window is shown
            run(window);
        }
        finally
        {
            window.Close();
            (LiquidGlass.Open, LiquidGlass.Sink) = (open, sink);
        }
    }

    /// <summary>Lets the window live until something is so.</summary>
    static void Wait(Func<bool> so, string what)
    {
        var until = Environment.TickCount64 + 15_000;
        var frame = new DispatcherFrame();
        var look = new DispatcherTimer(TimeSpan.FromMilliseconds(15), DispatcherPriority.Background, (_, _) => frame.Continue = !so() && Environment.TickCount64 < until, Dispatcher.CurrentDispatcher);
        Dispatcher.PushFrame(frame);
        look.Stop();
        Expect.That(so(), $"{what} did not come ({LiquidStatus.Current.State})");
    }
}
