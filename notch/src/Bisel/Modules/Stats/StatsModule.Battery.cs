using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Bisel.Core;
using Bisel.Theme;

namespace Bisel.Modules.Stats;

/// <summary>
/// Battery peeks: plugging in, unplugging and a low battery, decided by <see cref="BatteryPeekRule"/> from the
/// readings the stats sampler already takes. No timer of its own. Snapshot runs feed a stand-in battery instead of the real one.
/// </summary>
public sealed partial class StatsModule
{
    StatsSettings _set = new();
    readonly BatteryPeekRule _batteryRule = new();
    IDisposable? _peek;
    /// <summary>When the computer last woke (<see cref="Environment.TickCount64"/>). Readings in the next <see cref="WakeMs"/> are starting points.</summary>
    long _resumedAt = long.MinValue / 2;
    const int WakeMs = 10_000;

    void InitBatteryPeeks()
    {
        _set = _ctx.Settings.Get<StatsSettings>("stats");
        var demo = _ctx.Settings.ReadOnly;
        // Without a battery the section would be empty, so it is not listed at all. The stand-in of a diagnostics run has one. An
        // unknown status (BatteryFlag 255, seen early at login) lists it: only "no system battery" hides it.
        if (demo || HasBattery())
            _ctx.SettingsSections.Register(new SettingsSectionDescriptor("stats", L.T("stats.module.title"), "", 52, Section));
        if (demo)
            _ctx.Demos.Register(new DemoState("stats.peek-battery", "battery-peek", 60, () =>
            {
                var (glyph, text, brush) = BatteryPeekRule.Look(BatteryPeek.Charging, 80);
                var handle = _ctx.Shell.Peek(glyph, text, brush);
                return () => handle?.Dispose();
            }, View: "peek-battery"));
    }

    static bool HasBattery() => StatsNative.GetSystemPowerStatus(out var ps) && ps.BatteryFlag != 128;

    /// <summary>UI thread. With both switches off nothing is tracked, so turning one on starts from the next reading.</summary>
    void FeedBattery(BatteryReading r)
    {
        if (!_set.PowerPeek && !_set.LowBattery) { _batteryRule.Restart(); return; }
        // After waking, the OS can report the power source and the level late or out of order: each reading in the window is a starting
        // point, so a cable plugged in while asleep does not peek.
        if (Environment.TickCount64 - _resumedAt < WakeMs) _batteryRule.Restart();
        var peek = _batteryRule.Next(r, _set.PowerPeek, _set.LowBattery);
        // A pending plug-in samples again soon instead of at the next tick. Not in diagnostics, where no sampler feeds the rule.
        if (_batteryRule.Pending && !_ctx.Settings.ReadOnly) _thread.Change(_sampleJob, 1500);
        if (peek == BatteryPeek.None || r.Percent is not { } level) return;
        var (glyph, text, brush) = BatteryPeekRule.Look(peek, level);
        _peek = _ctx.Shell.Peek(glyph, text, brush);
    }

    void SetSwitch(bool power, bool value)
    {
        if (power) _set.PowerPeek = value; else _set.LowBattery = value;
        _ctx.Settings.Save("stats", _set);
        if (value) _batteryRule.Restart();
    }

    FrameworkElement Section()
    {
        var page = UiKit.Page(L.T("stats.module.title"));
        FrameworkElement Switch(string id, string label, string hint, bool power, bool value)
        {
            var toggle = UiKit.Toggle(value, v => SetSwitch(power, v));
            AutomationProperties.SetAutomationId(toggle, id);
            return UiKit.SettingsRow(label, hint, toggle);
        }
        page.Children.Add(UiKit.SettingsGroup([
            Switch("stats-power-peek", L.T("stats.show-when-plugged-in-or-unplugged"), L.T("stats.show-when-plugged-in-or-unplugged.hint"), true, _set.PowerPeek),
            Switch("stats-low-battery", L.T("stats.warn-when-the-battery-is-low"), L.T("stats.warn-when-the-battery-is-low.hint"), false, _set.LowBattery),
        ], L.T("stats.battery")));
        return page;
    }
}
