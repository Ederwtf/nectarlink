using Bisel.Modules.Agents;
using Bisel.Modules.Ai;
using Bisel.Modules.Capture;
using Bisel.Modules.Clipboard;
using Bisel.Modules.ColorPicker;
using Bisel.Modules.FileTray;
using Bisel.Modules.Headphones;
using Bisel.Modules.Media;
using Bisel.Modules.Nectar;
using Bisel.Modules.Notes;
using Bisel.Modules.Notifications;
using Bisel.Modules.Pomodoro;
using Bisel.Modules.Search;
using Bisel.Modules.Stats;
using Bisel.Modules.Terminal;
using Bisel.Modules.Volume;
using Bisel.Modules.Weather;
using Bisel.Core;
using Bisel.Theme;

namespace Bisel.Modules;

/// <summary>The ONE place that names modules. A module the user turned off (general.json, DisabledModules) is never created.</summary>
public static class ModuleList
{
    public static readonly IReadOnlyList<ModuleInfo> All =
    [
        new("stats", L.Id("stats.module.title"), L.Id("stats.module.description"), () => new StatsModule(), Early: true, Glyph: ""),
        new("media", L.Id("media.module.title"), L.Id("media.module.description"), () => new MediaModule(), Early: true, Glyph: Glyphs.Music),
        new("nectar", L.Id("nectar.phone"), L.Id("nectar.description"), () => new NectarModule(), Early: true, Glyph: NectarModule.Icon),
        new("clipboard", L.Id("clipboard.module.title"), L.Id("clipboard.module.description"), () => new ClipboardModule(), Glyph: Glyphs.Clipboard),
        new("ai", L.Id("ai.module.title"), L.Id("ai.module.description"), () => new AiModule(),
            Glyph: Glyphs.Robot),
        new("agents", L.Id("agents.module.title"), L.Id("agents.module.description"), () => new AgentsModule(), Early: true, Glyph: AgentsModule.Icon),
        new("note", L.Id("note.module.title"), L.Id("note.module.description"), () => new NoteModule(), Glyph: Glyphs.Note),
        new("filetray", L.Id("filetray.module.title"), L.Id("filetray.module.description"), () => new FileTrayModule(), Glyph: Glyphs.Folder),
        new("notifications", L.Id("notifications.module.title"), L.Id("notifications.module.description"), () => new NotificationsModule(), Early: true, Glyph: NotifyIcons.Bell),
        new("capture", L.Id("capture.module.title"), L.Id("capture.module.description"), () => new CaptureModule(), Early: true, Glyph: ""),
        new("volume", L.Id("volume.module.title"), L.Id("volume.module.description"), () => new VolumeModule(), Glyph: Glyphs.Volume),
        new("headphones", L.Id("headphones.module.title"), L.Id("headphones.module.description"), () => new HeadphonesModule(), Glyph: HeadphonesModule.Icon),
        new("timer", L.Id("timer.module.title"), L.Id("timer.module.description"), () => new PomodoroModule(), Early: true,
            Glyph: ""),
        new("colorpicker", L.Id("colorpicker.module.title"), L.Id("colorpicker.module.description"), () => new ColorPickerModule(), Glyph: ""),
        new("weather", L.Id("weather.module.title"), L.Id("weather.module.description"), () => new WeatherModule(), Early: true, Glyph: WeatherModule.Sun),
        new("search", L.Id("search.module.title"), L.Id("search.module.description"), () => new SearchModule(),
            Glyph: ""),
        new("terminal", L.Id("terminal.module.title"), L.Id("terminal.module.description"),
            () => new TerminalModule(), Glyph: "", DefaultEnabled: false),
    ];

    /// <summary>Command line verbs (<c>Bisel.exe &lt;verb&gt; ...</c>). They run in Program.Main before WPF starts and return the exit code.</summary>
    public static readonly IReadOnlyDictionary<string, Func<string[], int>> Verbs = new Dictionary<string, Func<string[], int>>
    {
        ["notify"] = NotifyCli.Run,
        ["agent"] = AgentHook.Run,
        ["usage"] = UsageCli.Run,
        ["agents"] = AgentsCli.Run,
    };

    public static readonly IReadOnlyDictionary<string, (string Module, Action<Core.Consumers.ConsumerRequest> Validate)> ConsumerModules = new Dictionary<string, (string, Action<Core.Consumers.ConsumerRequest>)>
    {
        ["usage"] = ("ai", UsageCli.Validate), ["agents"] = ("agents", AgentsCli.Validate),
    };
}
