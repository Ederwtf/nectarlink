using System.Windows.Media;
using Bisel.Modules.ColorPicker;
using Bisel.Modules.Headphones;
using Bisel.Modules.Stats;
using Bisel.Modules.Weather;
using Bisel.Shell;

namespace Bisel.Tests;

/// <summary>What the tabs of one function work out before they show it.</summary>
static class TabChecks
{
    [Check("any number of tabs fits in the header, and a few are not stretched")]
    static void TabWidths()
    {
        var room = NotchWindow.PanelW - 24 - NotchWindow.TodayW - NotchWindow.ActionsW;
        for (var n = 1; n <= 17; n++)
        {
            var w = NotchWindow.TabWidth(n);
            Expect.That(n * w + (n - 1) * NotchWindow.TabGap + 6 <= room, $"{n} tabs of {w} do not fit in {room}");
            Expect.That(w is >= NotchWindow.TabMinW and <= NotchWindow.TabW, $"{n} tabs of {w}");
        }
        Expect.Same(NotchWindow.TabW, NotchWindow.TabWidth(5), "five tabs");
    }

    [Check("the color picker writes a color as CSS does")]
    static void ColorCodes()
    {
        string Codes(byte r, byte g, byte b) => string.Join(" | ", ColorPickerModule.Codes(Color.FromRgb(r, g, b)).Select(c => c.Code));
        Expect.Same("#4ADE80 | rgb(74, 222, 128) | hsl(142, 69%, 58%)", Codes(0x4A, 0xDE, 0x80), "green");
        Expect.Same("#FF0000 | rgb(255, 0, 0) | hsl(0, 100%, 50%)", Codes(255, 0, 0), "red");
        Expect.Same("#FF0001 | rgb(255, 0, 1) | hsl(0, 100%, 50%)", Codes(255, 0, 1), "a red that rounds to 360");
        Expect.Same("#000000 | rgb(0, 0, 0) | hsl(0, 0%, 0%)", Codes(0, 0, 0), "black");
        Expect.Same("#FFFFFF | rgb(255, 255, 255) | hsl(0, 0%, 100%)", Codes(255, 255, 255), "white");
        Expect.That(ColorPickerModule.Light(Colors.Yellow) && !ColorPickerModule.Light(Colors.Navy), "black is for light colors only");
        Expect.Same(null, ColorPickerModule.Parse("not a color"), "a settings file somebody wrote in");
    }

    [Check("the history keeps two minutes, and a clock that is set back starts it again")]
    static void History()
    {
        var h = new StatsHistory();
        var t = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        for (var i = 0; i < 300; i++) h.Add(new(t.AddSeconds(i), i, 0, null, 0, 0));
        Expect.Same(122, h.Points.Count, "points of two minutes, and the one before");
        Expect.Same(299.0, h.Points[^1].Cpu, "the newest");
        h.Add(new(t, 1, 0, null, 0, 0));
        Expect.That(h.Points.Count <= 2 && h.Points[^1].At == t, $"{h.Points.Count} points from the future stay");
    }

    [Check("the forecast has the next eight hours and a week, from now on")]
    static void Forecast()
    {
        var (place, f) = WeatherFormat.Demo();
        place.TimeZone = ""; // this computer's: not every one knows the others by name
        var view = WeatherFormat.Build(f, place, WeatherUnits.Metric, DateTime.UtcNow)!;
        Expect.Same(8, view.Hours.Count, "hours");
        Expect.Same(7, view.Days.Count, "days");
        var next = f.Points[1].Time.ToLocalTime();
        Expect.Same(next.ToString("HH:mm"), view.Hours[0].Time, "the first hour");
        f.Points.RemoveRange(30, f.Points.Count - 30);
        Expect.That(WeatherFormat.Build(f, place, WeatherUnits.Metric, DateTime.UtcNow)!.Days.Count is 2 or 3, "days of a short forecast");
    }

    [Check("headphones show a ring only for what is known")]
    static void HeadphoneRings()
    {
        var now = DateTime.UtcNow;
        var plain = new Headset(1) { Name = "A", Connected = true, OsBattery = 55 };
        var row = HeadphonesText.Row(plain, now);
        Expect.That(row is { Connected: true, Levels: [{ Percent: 55, Part: "" }] }, $"{row.Levels.Count} rings for one level");
        plain.OsBattery = null;
        Expect.Same(0, HeadphonesText.Row(plain, now).Levels.Count, "rings without a level");
        plain.Connected = false;
        Expect.That(!HeadphonesText.Row(plain, now).Equals(row), "a row that changed is another row");
    }
}
