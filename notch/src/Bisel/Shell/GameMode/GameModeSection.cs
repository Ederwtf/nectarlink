using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Bisel.Core;
using Bisel.Modules;
using Bisel.Theme;

namespace Bisel.Shell.GameMode;

/// <summary>Game mode settings page: override, detection, bar look and position, segments, per-process lists.</summary>
public static class GameModeSection
{
    static T Res<T>(string key) => (T)Application.Current.FindResource(key);

    internal static FrameworkElement Create(GameModeController game, Shortcuts keys, Registry<SegmentDescriptor> segments)
    {
        var s = game.Settings;
        var page = UiKit.Page(L.T("settings.gamemode.game-mode"));

        // Live status: what the bar is doing right now and why.
        var status = new TextBlock { FontSize = 12, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        var dot = UiKit.Glyph(Glyphs.Game, 14);
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 0, 12, 0), MinHeight = 44 };
        (dot.Margin, dot.VerticalAlignment) = (new Thickness(0, 0, 10, 0), VerticalAlignment.Center);
        sp.Children.Add(dot);
        sp.Children.Add(status);
        void ShowStatus()
        {
            status.Text = game.IsActive ? L.T("settings.gamemode.game-bar-showing", ShowReason(game.Reason)) : L.T("settings.gamemode.game-bar-not-showing-normal-notch");
            dot.SetResourceReference(TextBlock.ForegroundProperty, game.IsActive ? "AccentBrush" : "TextTertiaryBrush");
        }
        Action onState = ShowStatus;
        ShowStatus();
        // Override: same state as the hotkey and the tray menu.
        GameModeOverride[] modes = [GameModeOverride.Auto, GameModeOverride.ForceOn, GameModeOverride.ForceOff];
        var segBox = UiKit.Segments([L.T("settings.gamemode.auto"), L.T("settings.gamemode.force-on"), L.T("settings.gamemode.force-off")], Array.IndexOf(modes, game.Override), i => game.Override = modes[i]);
        Action<GameModeOverride> onOverride = m => segBox.Select(Array.IndexOf(modes, m));
        var modeRow = UiKit.SettingsRow(L.T("settings.gamemode.mode"), keys.Find("gamemode") is { Gesture.Length: > 0 } k
            ? L.T("settings.gamemode.auto-follows-the-detection-below-cycle", k.Gesture)
            : L.T("settings.gamemode.auto-follows-the-detection-below-cycle-with"), segBox);

        // Subscribe only while the page is on screen.
        page.Loaded += (_, _) => { game.StatusChanged += onState; game.OverrideChanged += onOverride; ShowStatus(); onOverride(game.Override); };
        page.Unloaded += (_, _) => { game.StatusChanged -= onState; game.OverrideChanged -= onOverride; };

        page.Children.Add(UiKit.SettingsGroup([sp, modeRow, UiKit.SettingsRow(L.T("settings.gamemode.automatic-detection"), L.T("settings.gamemode.automatic-detection.hint"),
            UiKit.Toggle(s.AutoDetect, v => { s.AutoDetect = v; game.SettingsChanged(true); }))]));

        // Look
        var look = new SettingsRows();
        look.Add(UiKit.SettingsRow(L.T("settings.gamemode.opacity"), null, Slider(30, 100, 5, s.Opacity * 100, v => $"{v:0}%", v => { s.Opacity = v / 100; game.SettingsChanged(); }, out _)));
        look.Add(UiKit.SettingsRow(L.T("settings.gamemode.height"), null, Slider(16, 40, 2, s.Height, v => $"{v:0} px", v => { s.Height = v; game.SettingsChanged(); }, out _)));

        // Position
        bool sync = false;
        Slider sx = null!, sy = null!;
        var xBox = Slider(-1500, 1500, 10, s.OffsetX, v => Math.Abs(v) >= 1500 ? L.T("settings.gamemode.edge") : $"{v:0} px", v => { if (sync) return; s.OffsetX = v; game.SettingsChanged(); }, out sx);
        var yBox = Slider(0, 400, 4, s.OffsetY, v => $"{v:0} px", v => { if (sync) return; s.OffsetY = v; game.SettingsChanged(); }, out sy);
        var presets = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var (label, x) in new[] { (L.T("settings.gamemode.left"), -10000.0), (L.T("settings.gamemode.center"), 0.0), (L.T("settings.gamemode.right"), 10000.0) })
        {
            var px = x;
            var b = new Button { Content = label, Margin = new Thickness(presets.Children.Count == 0 ? 0 : 8, 0, 0, 0) };
            b.Click += (_, _) =>
            {
                s.OffsetX = px;
                sync = true; sx.Value = Math.Clamp(px, sx.Minimum, sx.Maximum); sync = false;   // offsets beyond the slider range clamp to the screen edge
                game.SettingsChanged();
            };
            presets.Children.Add(b);
        }
        look.Add(UiKit.SettingsRow(L.T("settings.gamemode.position"), L.T("settings.gamemode.position.hint"), presets));
        look.Add(UiKit.SettingsRow(L.T("settings.gamemode.horizontal-offset"), null, xBox));
        look.Add(UiKit.SettingsRow(L.T("settings.gamemode.vertical-offset"), L.T("settings.gamemode.vertical-offset.hint"), yBox));
        page.Children.Add(UiKit.SettingsGroup(look, L.T("settings.gamemode.bar")));

        // Segments
        page.Children.Add(UiKit.SettingsGroup(segments.Items.Where(x => x.Slot == SegmentSlot.GameBar).Select(sd =>
            UiKit.SettingsRow(sd.Title, sd.Hint, UiKit.Toggle(game.IsSegmentOn(sd.Id), v => game.SetSegment(sd.Id, v)))), L.T("settings.gamemode.segments"), L.T("settings.gamemode.segments-without-data-stay-hidden-a")));

        // Per-process lists
        var always = new ListEditor(L.T("settings.gamemode.always-use-game-mode"), L.T("settings.gamemode.process-names-that-get-the-bar"), s.AlwaysGame, game);
        var never = new ListEditor(L.T("settings.gamemode.never-use-game-mode"), L.T("settings.gamemode.exempt-apps-for-example-a-borderless"), s.NeverGame, game);
        always.Other = never; never.Other = always;
        page.Children.Add(always.Root);
        page.Children.Add(never.Root);
        return page;
    }

    /// <summary>The controller's reason in the interface language. The controller keeps its English text ("Listed: game.exe", "Forced on") for the log.</summary>
    static string ShowReason(string reason) =>
        reason.StartsWith("Listed: ", StringComparison.Ordinal) ? L.T("settings.gamemode.listed", reason["Listed: ".Length..])
        : reason.StartsWith("Fullscreen: ", StringComparison.Ordinal) ? L.T("settings.gamemode.fullscreen", reason["Fullscreen: ".Length..])
        : reason switch
        {
            "Off" => L.T("settings.gamemode.reason-off"),
            "Forced on" => L.T("settings.gamemode.reason-forced-on"),
            "Forced off" => L.T("settings.gamemode.reason-forced-off"),
            "Detection is off" => L.T("settings.gamemode.reason-detection-off"),
            _ => reason,
        };

    static StackPanel Slider(double min, double max, double step, double value, Func<double, string> format, Action<double> set, out Slider slider)
    {
        var label = new TextBlock { Width = 64, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Text = format(value) };
        var s = slider = new Slider { Minimum = min, Maximum = max, Value = Math.Clamp(value, min, max), Width = 180, SmallChange = step, LargeChange = step * 5, TickFrequency = step, IsSnapToTickEnabled = true };
        s.ValueChanged += (_, e) => { label.Text = format(e.NewValue); set(e.NewValue); };
        var p = new StackPanel { Orientation = Orientation.Horizontal };
        p.Children.Add(s);
        p.Children.Add(label);
        return p;
    }

    /// <summary>Add/remove editor for a process name list. Names are stored as "name.exe", lower case, unique across both lists.</summary>
    sealed class ListEditor
    {
        readonly List<string> _list;
        readonly GameModeController _game;
        readonly SettingsRows _rows = new();
        readonly Grid _entry = new() { Margin = new Thickness(8) };
        readonly TextBox _input = new();
        public ListEditor? Other;
        public StackPanel Root { get; }

        public ListEditor(string title, string hint, List<string> list, GameModeController game)
        {
            _list = list; _game = game;
            var add = new Button { Content = L.T("settings.gamemode.add"), Margin = new Thickness(8, 0, 0, 0) };
            var pick = new Button { Content = L.T("settings.gamemode.running-apps"), Margin = new Thickness(8, 0, 0, 0) };
            var input = _entry;
            input.ColumnDefinitions.Add(new ColumnDefinition());
            input.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            input.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(add, 1); Grid.SetColumn(pick, 2);
            input.Children.Add(_input); input.Children.Add(add); input.Children.Add(pick);
            _input.ToolTip = L.T("settings.gamemode.executable-name-for-example-game-exe.tip");
            _input.KeyDown += (_, e) => { if (e.Key == Key.Enter) Add(_input.Text); };
            add.Click += (_, _) => { Add(_input.Text); };
            pick.Click += (_, _) => { ShowRunning(pick); };
            Root = UiKit.SettingsGroup(_rows, title, hint);
            Rebuild();
        }

        public void Rebuild()
        {
            _rows.Children.Clear(); // the entry goes back in below
            _rows.Set([.. _list.Select(Row), _entry]);
        }

        FrameworkElement Row(string name)
        {
            var g = new Grid { Margin = new Thickness(12, 4, 8, 4), MinHeight = 32 };
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.Children.Add(new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
            var x = new Button { Content = Glyphs.Close, Style = Res<Style>("IconButton"), ToolTip = L.T("settings.gamemode.remove.tip"), Width = 26, Height = 26 };
            Grid.SetColumn(x, 1);
            x.Click += (_, _) => { _list.Remove(name); _game.SettingsChanged(true); Rebuild(); };
            g.Children.Add(x);
            return g;
        }

        void Add(string text)
        {
            var n = GameClassifier.Normalize(text);
            if (n.Length == 0 || n.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return;
            var name = n + ".exe";
            _input.Clear();
            if (_list.Any(e => GameClassifier.Normalize(e) == n)) return;
            if (Other is { } o && o._list.RemoveAll(e => GameClassifier.Normalize(e) == n) > 0) o.Rebuild();
            _list.Add(name);
            _game.SettingsChanged(true);
            Rebuild();
        }

        // Only when asked: enumerating processes is not free, so it never runs in the background.
        async void ShowRunning(Button anchor)
        {
            anchor.IsEnabled = false;
            var names = await Task.Run(() =>
            {
                var set = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var p in Process.GetProcesses())
                {
                    try { if (p.MainWindowHandle != 0 && p.Id != Environment.ProcessId) set.Add(p.ProcessName); }
                    catch { /* access denied */ }
                    finally { p.Dispose(); }
                }
                return set;
            });
            anchor.IsEnabled = true;
            var menu = new ContextMenu { PlacementTarget = anchor, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom, MaxHeight = 320 };
            foreach (var n in names.Take(60))
            {
                var item = new MenuItem { Header = n + ".exe" };
                item.Click += (_, _) => Add(n);
                menu.Items.Add(item);
            }
            if (menu.Items.Count == 0) menu.Items.Add(new MenuItem { Header = L.T("settings.gamemode.no-windowed-apps-found"), IsEnabled = false });
            menu.IsOpen = true;
        }
    }
}
