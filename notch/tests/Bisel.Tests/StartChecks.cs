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
