using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Threading;
using Bisel.Core;

namespace Bisel.Theme.Liquid;

/// <summary>glass\config.json: the numbers of the glass, for whoever wants to turn them by hand. What is null there, or missing, follows Settings.</summary>
internal sealed record GlassConfig
{
    public static readonly GlassConfig Standard = new();

    /// <summary>The strength of the bend. 0: a pane that only blurs. 1: as built.</summary>
    public double Refraction { get; init; } = 1;
    /// <summary>How deep the curved edge is, in DIPs.</summary>
    public double Edge { get; init; } = 30;
    /// <summary>The blur in the body, in DIPs.</summary>
    public double Blur { get; init; } = 7;
    /// <summary>How far the colors part at the edge, as a share of the bend.</summary>
    public double ColorSplit { get; init; } = 0.05;
    /// <summary>0: clear. 100: almost black.</summary>
    public double? Tint { get; init; }
    /// <summary>The open panel's corners, in DIPs.</summary>
    public double? CornerRadius { get; init; }
    /// <summary>The light profile for a weak graphics chip.</summary>
    public bool? Eco { get; init; }

    static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true, AllowTrailingCommas = true, ReadCommentHandling = JsonCommentHandling.Skip,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, // a typing mistake says so instead of doing nothing
    };

    /// <summary>Every number inside its range, so no value can put the notch out of reach or make its text unreadable.</summary>
    /// <exception cref="JsonException">It is no config.json.</exception>
    public static GlassConfig Parse(string text)
    {
        var c = JsonSerializer.Deserialize<GlassConfig>(text, Json) ?? Standard;
        return c with
        {
            Refraction = Math.Clamp(c.Refraction, 0, 1.5), Edge = Math.Clamp(c.Edge, 4, 60), Blur = Math.Clamp(c.Blur, 0, 24), ColorSplit = Math.Clamp(c.ColorSplit, 0, 0.3),
            Tint = c.Tint is { } t ? Math.Clamp(t, 0, 100) : null, CornerRadius = c.CornerRadius is { } r ? Math.Clamp(r, 12, 64) : null,
        };
    }

    public LiquidLook Look(int tint, bool adapts, bool eco) => LiquidLook.Standard with
    {
        White = LiquidOptics.White(TintOr(tint)), Adapts = adapts, Refraction = Refraction, Depth = Edge, Blur = Math.Max(Blur, 0.01), Spread = ColorSplit, Eco = Eco ?? eco,
    };

    public int TintOr(int settings) => (int)Math.Round(Tint ?? settings);

    /// <summary>What the file says when there is none yet.</summary>
    public static string Template => $$"""
        // {{L.T("glass.config.1")}}
        // {{L.T("glass.config.2")}}
        {
          "refraction": 1.0,    // 0 … 1.5   {{L.T("glass.config.refraction")}}
          "edge": 30,           // 4 … 60    {{L.T("glass.config.edge")}}
          "blur": 7,            // 0 … 24    {{L.T("glass.config.blur")}}
          "colorSplit": 0.05,   // 0 … 0.3   {{L.T("glass.config.split")}}
          "tint": null,         // 0 … 100   {{L.T("glass.config.tint")}}
          "cornerRadius": null, // 12 … 64   {{L.T("glass.config.radius")}}
          "eco": null           // true | false   {{L.T("glass.config.eco")}}
        }

        """;
}

/// <summary>
/// The folder %APPDATA%\Bisel\glass, live: config.json and, if someone puts one there, LiquidGlass.hlsl. Every save counts at once. Windows says when something changes
/// there, so nothing is polled. A file with a mistake changes nothing: the last good one goes on, and <see cref="Problem"/> says what is wrong.
/// </summary>
internal sealed class GlassTuning : IDisposable
{
    public const string ConfigName = "config.json", ShaderName = "LiquidGlass.hlsl";
    /// <summary>An editor saves in several steps; they count once.</summary>
    const int SettleMs = 120;

    readonly string _folder;
    readonly Dispatcher? _dispatcher;
    readonly Timer _settle;
    readonly Lock _gate = new();
    FileSystemWatcher? _watcher;
    volatile bool _over;

    /// <param name="dispatcher">Where <see cref="Changed"/> is raised; null: on the thread that read the files.</param>
    public GlassTuning(string folder, Dispatcher? dispatcher)
    {
        (_folder, _dispatcher) = (folder, dispatcher);
        _settle = new Timer(_ => { if (!_over) Read(); });
    }

    public static string Folder => Path.Combine(Paths.DataDir, "glass");
    public string ConfigPath => Path.Combine(_folder, ConfigName);

    public GlassConfig Config { get; private set; } = GlassConfig.Standard;
    /// <summary>What is wrong with a file there, for Settings, or null.</summary>
    public string? Problem { get; private set; }
    /// <summary><see cref="Config"/> or <see cref="Problem"/> is another one.</summary>
    public event Action? Changed;

    /// <summary>Reads what is there and follows the folder from now on. The shader is compiled in the background.</summary>
    public void Start()
    {
        try
        {
            Directory.CreateDirectory(_folder);
            if (!File.Exists(ConfigPath)) File.WriteAllText(ConfigPath, GlassConfig.Template);
            _watcher = new FileSystemWatcher(_folder) { NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size };
            _watcher.Changed += Touched;
            _watcher.Created += Touched;
            _watcher.Deleted += Touched;
            _watcher.Renamed += Touched;
            _watcher.Error += (_, _) => _settle.Change(SettleMs, Timeout.Infinite);
            _watcher.EnableRaisingEvents = true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { Log.Warn("The glass folder is not followed", ex); }
        _settle.Change(0, Timeout.Infinite);
    }

    void Touched(object s, FileSystemEventArgs e)
    {
        if (e.Name is ConfigName or ShaderName || (e as RenamedEventArgs)?.OldName is ConfigName or ShaderName) _settle.Change(SettleMs, Timeout.Infinite);
    }

    /// <summary>Reads both files now. On any thread; two reads never run at once.</summary>
    public void Read()
    {
        lock (_gate)
        {
            var (config, problem) = (Config, (string?)null);
            try { config = Text(ConfigName) is { } text ? GlassConfig.Parse(text) : GlassConfig.Standard; }
            catch (JsonException ex) { problem = $"{ConfigName}: {(ex.LineNumber is { } line ? L.T("glass.line", line + 1) + ": " : "")}{ex.Message.Split(" Path:")[0].Split(" LineNumber:")[0]}"; }
            catch (IOException ex) { problem = $"{ConfigName}: {ex.Message}"; }
            try { if (LiquidCode.Use(Text(ShaderName)) is { } wrong) problem ??= $"{ShaderName}: {wrong.Split('\n')[0].Trim()}"; }
            catch (IOException ex) { problem ??= $"{ShaderName}: {ex.Message}"; }
            if (config == Config && problem == Problem) return;
            if (problem is not null && problem != Problem) Log.Warn($"Glass: {problem}");
            (Config, Problem) = (config, problem);
        }
        if (_dispatcher is null) Changed?.Invoke(); else _dispatcher.BeginInvoke(() => Changed?.Invoke());
    }

    /// <summary>A file's text, null without one. The editor may still have it open: a moment later it does not.</summary>
    string? Text(string name)
    {
        var path = Path.Combine(_folder, name);
        for (var tries = 0; ; tries++)
            try { return File.Exists(path) ? File.ReadAllText(path) : null; }
            catch (IOException) when (tries < 4) { Thread.Sleep(40); }
    }

    public void Dispose()
    {
        _over = true;
        _watcher?.Dispose();
        _settle.Dispose();
    }
}
