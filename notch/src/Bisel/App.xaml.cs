using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Bisel.Core;
using Bisel.Core.Consumers;
using Bisel.Modules;
using Bisel.Shell;
using Bisel.Shell.Diagnostics;
using Bisel.Shell.GameMode;
using Bisel.Shell.Settings;
using Bisel.Theme;

namespace Bisel;

public partial class App : Application
{
    // Cold start: the UI thread spends ~200 ms in first-use costs (font cache, text stack, control type loads). A pool thread pays
    // them in parallel. Nothing here touches a DispatcherObject.
    static App()
    {
        // English UI text: numbers ("20.8/31.9 GB") and dates must not come out in the OS language either.
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = UiCulture.Value;
        System.Globalization.CultureInfo.CurrentCulture = UiCulture.Value;
        Warm();
    }

    static void Warm() => Task.Run(() =>
    {
        try
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var (family, text) in new[] { ("Segoe UI Variable Text, Segoe UI", "CPU 12% RAM 4.2/15.7 GB 09:41"), ("Segoe Fluent Icons, Segoe MDL2 Assets", "") })
            {
                var tf = new System.Windows.Media.Typeface(new System.Windows.Media.FontFamily(family), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
                _ = new System.Windows.Media.FormattedText(text, inv, FlowDirection.LeftToRight, tf, 12, null!, 1.0).Width;
            }
            foreach (var t in new[] { typeof(Window), typeof(Button), typeof(ToggleButton), typeof(TextBox), typeof(ComboBox), typeof(Slider), typeof(ScrollViewer), typeof(Border), typeof(Grid), typeof(StackPanel), typeof(TextBlock), typeof(Image) })
                System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(t.TypeHandle);
            _ = System.Text.Json.JsonSerializer.Deserialize<GeneralSettings>("{}", SettingsStore.Json);
        }
        catch { /* warm-up only */ }
    });

    Mutex? _mutex;
    HotkeyService? _hotkeys;
    ForegroundWatcher? _foreground;
    TrayIcon? _tray;
    SettingsStore? _store;
    ShellController? _shell;
    // --debug-control: the debug channel (Shell/Diagnostics/DebugChannel.cs) opens once the shell and every module are up.
    bool _debugControl;
    IDisposable? _debug;
    ConsumerHost? _consumers;
    readonly HashSet<string> _running = new(StringComparer.OrdinalIgnoreCase);
    readonly List<IDisposable> _moduleResources = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Log.InstallHandlers(this);
        // No ProcessRenderMode here or anywhere: WPF draws with the graphics card and falls back to its software renderer by itself where there is none.
        // What a software frame of the open panel costs at 200%: ARCHITECTURE.md, Performance rules.
        // Dev tool: Bisel.exe --snapshot <dir> [--appearance light|dark] renders every view to PNG and exits (see Shell/Snapshot.cs).
        var diag = DiagnosticOptions.Parse(e.Args);
        // --measure boots the same way (read-only, no mutex, demo data).
        var snapDir = diag.RunsOnce ? diag.Dir : null;
        _debugControl = diag.Mode == DiagnosticMode.DebugControl;
        if (snapDir is null)
        {
            // BISEL_INSTANCE keeps parallel test runs apart. --restart: the previous instance is shutting down, wait for its mutex.
            var m = new Mutex(true, @"Local\Bisel.SingleInstance" + (Environment.GetEnvironmentVariable("BISEL_INSTANCE") is { Length: > 0 } i ? "." + i : ""), out var first);
            if (!first)
            {
                var ok = false;
                if (e.Args.Contains("--restart"))
                {
                    try { ok = m.WaitOne(10_000); }
                    catch (AbandonedMutexException) { ok = true; }
                }
                if (!ok) { m.Dispose(); Shutdown(); return; }
            }
            _mutex = m;
        }
        try { Boot(snapDir, diag); }
        catch (Exception ex)
        {
            Log.Crash("Startup", ex);
            Shutdown(1);
        }
    }
    void Boot(string? snapDir, DiagnosticOptions diag)
    {
        _store = new SettingsStore { ReadOnly = snapDir is not null };
        var gs = _store.Get<GeneralSettings>("general");
        // --measure loads like a normal start (early modules first, the rest and Game mode at idle); a snapshot loads everything at once.
        var measure = diag.Mode == DiagnosticMode.Measure;
        if (snapDir is not null) // snapshots load every module, follow the system appearance unless told otherwise and never what is saved
        {
            gs.Pinned = false; gs.DisabledModules = [];
            gs.LocalEnabledModules = ModuleList.All.Where(i => !i.DefaultEnabled).Select(i => i.Id).ToList();
            gs.Material = Enum.TryParse<NotchMaterial>(diag.Material, true, out var material) ? material : NotchMaterial.Melt;
            gs.PillStyle = Enum.TryParse<PillStyle>(diag.Pill, true, out var pill) ? pill : PillStyle.Minimal;
            gs.Theme = diag.Appearance switch { "light" => ThemeChoice.Light, "dark" => ThemeChoice.Dark, _ => ThemeChoice.System };
        }
        // Notch position: settings from before it existed keep their per-app spots; everyone else gets one spot. Saved with the next save.
        gs.NotchPosition ??= NotchPlacement.Resolve(null, gs.NotchSpots.Count);
        Motion.Refresh(gs.ReduceMotion);
        ThemeManager.Apply(gs);
        var bus = new EventBus(Dispatcher);
        var cards = new Registry<CardDescriptor>();
        var tabs = new Registry<TabDescriptor>();
        var sections = new Registry<SettingsSectionDescriptor>();
        var segments = new Registry<SegmentDescriptor>();
        var states = new Registry<PillState>();
        var demos = new Registry<DemoState>();
        var debugCommands = new Registry<DebugCommand>();
        var quickActions = new Registry<QuickActionDescriptor>();
        var drops = new Registry<DropSourceDescriptor>();

        var window = new NotchWindow { Offscreen = snapDir is not null, LiquidForbidden = snapDir is not null }; // a diagnostics run never captures the screen
        window.InitHandle();
        CaptureExclusion.Cover(window);
        CaptureExclusion.Set(gs.HideFromCapture);
        gs.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(GeneralSettings.HideFromCapture)) CaptureExclusion.Set(gs.HideFromCapture); };
        _hotkeys = new HotkeyService(window.Source);
        _foreground = new ForegroundWatcher();
        _foreground.Start();
        var layout = new CardLayout(cards, gs);
        var shortcuts = new Shortcuts(_hotkeys, _store);
        var sounds = new Sounds(_store);
        _shell = new ShellController(window, gs, _store, shortcuts, _foreground, layout, tabs, sections, segments, quickActions, drops, states);
        if (snapDir is not null) _shell.Room.Frozen = true; // the window that happens to be in front must not tuck or move the pill in the images
        var shell = _shell;
        shell.AddShortcuts();

        // Modules the user turned off are never created. A change in Settings, Features applies on the next start.
        var bootDisabled = ModuleList.All.Where(i => !i.IsEnabled(gs)).Select(i => i.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var enabled = ModuleList.All.Where(i => !bootDisabled.Contains(i.Id)).ToList();
        var consumers = new ConsumerRegistry();
        foreach (var (command, endpoint) in ModuleList.ConsumerModules) consumers.Define(command, endpoint.Module, bootDisabled.Contains(endpoint.Module), endpoint.Validate);
        Log.Info($"Modules: {string.Join(", ", enabled.Select(i => i.Id))} (off: {(bootDisabled.Count == 0 ? "none" : string.Join(", ", bootDisabled))})");

        // Built-in tab and settings sections (modules add theirs in Initialize).
        tabs.Register(new TabDescriptor("home", L.T("shell.home"), Glyphs.Home, 0, () => new HomeView(layout, shell)));
        sections.Register(new SettingsSectionDescriptor("features", L.T("settings.features.title"), Glyphs.Apps, 5, () => FeaturesSection.Create(gs, _store!, ModuleList.All, bootDisabled, Restart, layout, tabs, segments)));
        sections.Register(new SettingsSectionDescriptor("general", L.T("settings.general.title"), Glyphs.Settings, 0, () => GeneralSection.Create(gs, Restart, shell.Nudge.ResetAll, shell.Nudge.SetMode)));
        sections.Register(new SettingsSectionDescriptor("about", L.T("settings.about.title"), "\uE946", 1000, () => AboutSection.Create(() => Shutdown())));
        sections.Register(new SettingsSectionDescriptor("appearance", L.T("settings.appearance.title"), Glyphs.Color, 2, () => AppearanceSection.Create(gs, layout, shell)));
        sections.Register(new SettingsSectionDescriptor("hotkeys", L.T("settings.hotkeys.title"), "", 7, () => HotkeysSection.Create(shortcuts)));
        sections.Register(new SettingsSectionDescriptor("sounds", L.T("settings.sounds.title"), Glyphs.Volume, 8, () => SoundsSection.Create(sounds)));
        sections.Register(new SettingsSectionDescriptor("gamemode", L.T("settings.gamemode.title"), Glyphs.Game, 20, () => GameModeSection.Create(shell.GameMode, shortcuts, segments)));

        var ctx = new ModuleContext
        {
            Bus = bus, Settings = _store, Hotkeys = _hotkeys, Shell = shell, Dispatcher = Dispatcher,
            Cards = cards, Tabs = tabs, SettingsSections = sections, Segments = segments, States = states, Search = new(), Shortcuts = shortcuts, Sounds = sounds, Demos = demos, DebugCommands = debugCommands, QuickActions = quickActions, Drops = drops,
            Consumers = consumers, Diagnostic = snapDir is not null || _debugControl,
        };
        var built = new List<(string Id, INotchModule Module)>();
        List<INotchModule> Init(IEnumerable<ModuleInfo> list)
        {
            var done = new List<INotchModule>();
            foreach (var info in list)
            {
                INotchModule m;
                try { m = info.Create(); }
                catch (Exception ex) { consumers.Complete(info.Id, false); Log.Error($"Module '{info.Id}' failed to create", ex); continue; }
                done.Add(m);
                built.Add((info.Id, m));
                if (m is IDisposable resource) _moduleResources.Add(resource);
                cards.RegistrationOwner = tabs.RegistrationOwner = segments.RegistrationOwner = info.Id;
                try { m.Initialize(ctx); _running.Add(info.Id); consumers.Complete(info.Id, true); }
                catch (Exception ex) { consumers.Complete(info.Id, false); Log.Error($"Module '{info.Id}' failed to initialize", ex); }
                finally { cards.RegistrationOwner = tabs.RegistrationOwner = segments.RegistrationOwner = ""; }
            }
            return done;
        }
        // Cold start: the pill needs only the Early modules (they register pill and glance segments). The rest, and Game mode, start right
        // after the first frame. Queued before shell.Start so late modules register their tabs and cards before the panel is first built.
        var early = Init(enabled.Where(i => i.Early || (snapDir is not null && !measure)));
        if (snapDir is null || measure)
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, () =>
            {
                shell.GameMode.Start();
                shell.SetCadenceAware(early.Concat(Init(enabled.Where(i => !i.Early))).OfType<ICadenceAware>());
                shell.AddTabShortcuts();
            });
        shell.Start();
        if (snapDir is not null && !measure) { shell.GameMode.Start(); shell.AddTabShortcuts(); }
        shell.SetCadenceAware(early.OfType<ICadenceAware>());
        window.Show();
        window.Reposition();

        // Any text input in the panel activates the window on mouse down so typing works despite WS_EX_NOACTIVATE.
        var handler = new MouseButtonEventHandler(OnTextMouseDown);
        EventManager.RegisterClassHandler(typeof(TextBoxBase), UIElement.PreviewMouseDownEvent, handler);
        EventManager.RegisterClassHandler(typeof(PasswordBox), UIElement.PreviewMouseDownEvent, handler);

        if (snapDir is not null)
        {
            var scene = new SnapshotScene(window, shell, tabs, sections, layout, demos);
            if (diag.Mode == DiagnosticMode.Snapshot) Snapshot.Run(scene, diag, Shutdown);
            else Measure.Run(diag, new DiagnosticHost(scene, gs, _store, shortcuts, layout, cards, sections, segments, ctx.Search, built), Shutdown);
            return;
        }
        _tray = new TrayIcon(window, shell, shortcuts, () => Shutdown());
        // Only the user's own Bisel: not a run with a data folder of its own, nor one that is being tested.
        if (gs.StartWithWindows && !_debugControl && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("BISEL_DATA_DIR")))
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, Autostart.Modernize);
        try
        {
            _consumers = new ConsumerHost((request, ct) => Dispatcher.InvokeAsync(() => consumers.Capture(request),
                System.Windows.Threading.DispatcherPriority.Background, ct).Task);
        }
        catch (Exception ex) { Log.Error("Consumer service failed to start", ex); }
        if (_debugControl)
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, () => StartDebug(window, shell, shortcuts, tabs, sections, debugCommands, bootDisabled));
        // Far less processor time than time: it waited, for the disk or for whatever else starts with Windows.
        using var me = System.Diagnostics.Process.GetCurrentProcess();
        var took = (DateTime.Now - me.StartTime).TotalMilliseconds;
        Log.Info($"Started in {took:0} ms, {took - (Environment.TickCount64 - Program.Began):0} of them before its own code ran, with {me.TotalProcessorTime.TotalMilliseconds:0} ms of processor time");
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    void StartDebug(NotchWindow window, ShellController shell, Shortcuts shortcuts, Registry<TabDescriptor> tabs, Registry<SettingsSectionDescriptor> sections, Registry<DebugCommand> debugCommands,
        HashSet<string> bootDisabled)
    {
        try { _debug = DebugChannel.Start(new DebugHost(window, shell, shortcuts, tabs, sections, debugCommands, bootDisabled, _running, () => Shutdown())); }
        catch (Exception ex) { Log.Error("Debug channel failed to start", ex); }
    }

    /// <summary>Starts a fresh instance (it waits for our mutex, released last in OnExit) and quits.</summary>
    public static void Restart()
    {
        // The new instance reads general.json (the interface language) before it waits for this one: write pending changes first.
        (Current as App)?._store?.Flush();
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!, "--restart") { UseShellExecute = false });
        Current.Shutdown();
    }

    void OnTextMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not DependencyObject d || Window.GetWindow(d) is not NotchWindow) return;
        _shell?.RequestKeyboardFocus();
        Dispatcher.BeginInvoke(() => Keyboard.Focus((IInputElement)sender));
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            _debug?.Dispose();
            _consumers?.Dispose();
            foreach (var resource in _moduleResources)
                try { resource.Dispose(); } catch (Exception ex) { Log.Warn("Module cleanup failed", ex); }
            _tray?.Dispose();
            _hotkeys?.UnregisterAll();
            _foreground?.Dispose();
            _store?.Flush();
            _mutex?.ReleaseMutex();
        }
        catch (Exception ex) { Log.Warn("Exit cleanup failed", ex); }
        base.OnExit(e);
    }
}
