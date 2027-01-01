using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Interop;
using Bisel.Core;
using Bisel.Interop;
using Bisel.Modules.Nectar;
using Bisel.Shell;
using Bisel.Shell.GameMode;
using Bisel.Theme.Liquid;

namespace Bisel.Tests;

static class SpringChecks
{
    [Check("a spring gets there, stands still, and keeps its speed when it is turned around")]
    static void Springs()
    {
        var s = new Spring(0);
        s.To(1, 0.4, 0.8);
        for (var i = 0; i < 12; i++) s.Step(1 / 60.0);
        var speed = s.Speed;
        Expect.That(speed > 0 && s.Value is > 0.2 and < 1.2, "on its way");
        s.To(0, 0.4, 1);
        Expect.Same(speed, s.Speed, "speed at the turn");
        for (var i = 0; i < 120; i++) s.Step(1 / 60.0);
        Expect.That(s.Resting && s.Value == 0, "at rest");
        var none = default(Spring);
        Expect.That(none.Resting && none.Step(0.1) == 0, "one that was never set");
        // A late frame lands where many small ones do.
        var (a, b) = (new Spring(0), new Spring(0));
        a.To(1, 0.4, 0.7); b.To(1, 0.4, 0.7);
        for (var i = 0; i < 100; i++) a.Step(0.001);
        b.Step(0.1);
        Expect.Near(a.Value, b.Value, 1e-6, "one step or a hundred");
    }
}

static partial class WindowChecks
{
    [Check("a full screen is told from a maximized window, and what is off or on the never list still lets the glass rest")]
    static void FullScreen()
    {
        var failed = GameClassifier.SelfTest();
        Expect.That(failed.Count == 0, string.Join(", ", failed));
    }

    [Check("the window of the glass lets every click through and never takes the focus")]
    static void ClickThrough()
    {
        Expect.That((LiquidHost.ExStyle & (Native.WS_EX_TRANSPARENT | Native.WS_EX_LAYERED | Native.WS_EX_NOACTIVATE)) == (Native.WS_EX_TRANSPARENT | Native.WS_EX_LAYERED | Native.WS_EX_NOACTIVATE), "its style");
        var under = new Window { Left = 100, Top = 100, Width = 300, Height = 200, WindowStyle = WindowStyle.None, ShowActivated = false, Topmost = true, Title = "under" };
        under.Show();
        // What else is open can be over it, above all the terminal this runs in: then a click says nothing about the glass.
        var below = new WindowInteropHelper(under).Handle;
        var at = under.PointToScreen(new Point(under.ActualWidth / 2, under.ActualHeight / 2));
        var point = (long)(int)at.Y << 32 | (uint)(int)at.X;
        var first = WindowFromPoint(point);
        if (first != below)
        {
            under.Close();
            throw new SkipException($"another window is over the test's: {Name(first)}");
        }
        var above = new Window { Left = 100, Top = 100, Width = 300, Height = 200, WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = null, ShowActivated = false, Topmost = true };
        above.Show();
        try
        {
            using var host = new LiquidHost(new WindowInteropHelper(above).Handle) { Wanted = true };
            Expect.Same(LiquidHost.HTTRANSPARENT, SendMessageW(host.Hwnd, LiquidHost.WM_NCHITTEST, 0, (150 << 16) | 150), "what it says to a click");
            Expect.Same(LiquidHost.MA_NOACTIVATE, SendMessageW(host.Hwnd, LiquidHost.WM_MOUSEACTIVATE, 0, 0), "what it says to being activated");
            var hit = WindowFromPoint(point);
            if (hit == below) return;
            if (OnWine) throw new SkipException("Wine does not look through layered windows; it answers a click as it should");
            Expect.That(hit != host.Hwnd, "a click lands on the glass");
            Expect.That(hit != new WindowInteropHelper(above).Handle, "a click lands on the empty window over the glass");
            throw new SkipException($"another window came over the test's: {Name(hit)}");
        }
        finally { above.Close(); under.Close(); }
    }

    static string Name(nint hwnd)
    {
        var name = new char[256];
        return new string(name, 0, Math.Max(0, GetClassNameW(hwnd, name, name.Length)));
    }

    [Check("the notch's windows are left out of the display's capture")]
    static void LeftOut()
    {
        if (OnWine) throw new SkipException("Wine has no capture exclusion");
        var w = new Window { Left = 0, Top = 0, Width = 60, Height = 40, WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = null, ShowActivated = false };
        CaptureExclusion.Cover(w);
        CaptureExclusion.Require(true);
        try
        {
            w.Show();
            Expect.That(CaptureExclusion.IsExcluded(new WindowInteropHelper(w).Handle), "WDA_EXCLUDEFROMCAPTURE");
        }
        finally { CaptureExclusion.Require(false); w.Close(); }
    }

    public static bool OnWine => NativeLibrary.TryLoad("ntdll.dll", out var ntdll) && NativeLibrary.TryGetExport(ntdll, "wine_get_version", out _);

    [LibraryImport("user32.dll")] private static partial nint SendMessageW(nint hwnd, uint msg, nint w, nint l);
    [LibraryImport("user32.dll")] private static partial nint WindowFromPoint(long point); // x in the low half, y in the high one
    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)] private static partial int GetClassNameW(nint hwnd, [Out] char[] name, int max);
}

static class NectarChecks
{
    [Check("NectarLink proves itself as its documentation says")]
    static void Proof()
    {
        var token = string.Concat(Enumerable.Repeat("ab", 32));
        Expect.Same("9474eaae11d2522f2d7e9ee09b6e14d2d7d23ff4d371724dba4daf842e13c417", NectarClient.Proof(token, "00112233445566778899aabbccddeeff", 53320), "the proof");
    }

    [Check("its answer is read, also with less in it than expected")]
    static void Answer()
    {
        var a = NectarAnswer.Parse(Encoding.UTF8.GetBytes("""
            { "ok": true, "api": 3, "revision": "5f0c", "devicesReady": true, "media": null, "devices": [
              { "id": "a1", "name": "Work phone", "platform": "android", "online": true, "link": "lan", "lastSeen": null, "battery": { "level": 84, "charging": true, "fullInMinutes": 35 }, "ringing": false },
              { "id": "b2", "name": "Old phone", "online": false, "lastSeen": 1730000000 } ] }
            """));
        Expect.That(a is { Revision: "5f0c", Ready: true, Phones.Count: 2 }, "the answer");
        Expect.That(a.Phones[0] is { Name: "Work phone", Online: true, Link: "lan", Battery: 84, Charging: true, FullInMinutes: 35, Ringing: false }, "the first phone");
        Expect.That(a.Phones[1] is { Online: false, Battery: null, LastSeen: not null }, "the second phone");
        Expect.Same("a1", NectarModule.Best(a.Phones, "b2")?.Id, "the one that is online goes first");
    }

    [Check("a low battery is told once at 20 and once at 10, and again only after charging")]
    static void Battery()
    {
        var rule = new NectarBattery();
        NectarPhone At(int level, bool charging = false) => new("a", "A", true, "lan", level, charging, null, false, null);
        int?[] told = [.. new[] { At(50), At(21), At(20), At(19), At(11), At(9), At(5), At(6, true), At(40, true), At(18) }.Select(rule.Next)];
        Expect.Same("20,9,18", string.Join(",", told.Where(t => t is not null)), "warnings");
    }
}

static partial class TextChecks
{
    [GeneratedRegex(@"\{\d+[^}]*\}")] private static partial Regex Places();

    [Check("every text is there in both languages, with the same places")]
    static void Languages()
    {
        Dictionary<string, string> Read(string code)
        {
            using var s = typeof(L).Assembly.GetManifestResourceStream($"Bisel.Locales.{code}.json")!;
            return JsonDocument.Parse(s).RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.ToString());
        }
        var (en, es) = (Read("en"), Read("es"));
        string[] missing = [.. en.Keys.Except(es.Keys).Concat(es.Keys.Except(en.Keys)).Where(k => !k.EndsWith(".many"))];
        Expect.That(missing.Length == 0, "only in one: " + string.Join(", ", missing.Take(10)));
        foreach (var (k, v) in en)
            Expect.Same(string.Join(" ", Places().Matches(v).Select(m => m.Value[..2]).Order().Distinct()), string.Join(" ", Places().Matches(es[k]).Select(m => m.Value[..2]).Order().Distinct()), k);
    }
}
