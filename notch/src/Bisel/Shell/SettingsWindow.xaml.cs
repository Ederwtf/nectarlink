using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Bisel.Core;
using Bisel.Interop;
using Bisel.Modules;
using Bisel.Theme;

namespace Bisel.Shell;

/// <summary>Normal activatable window. The sidebar lists every registered settings section; section views are created lazily, once.</summary>
public partial class SettingsWindow : Window
{
    const double Bar = 52;
    static SettingsWindow? _instance;
    readonly Dictionary<string, FrameworkElement> _views = new();
    readonly Dictionary<string, RadioButton> _buttons = new();
    readonly List<TextBlock> _icons = [];
    readonly Registry<SettingsSectionDescriptor> _sections;
    readonly VisualBrush _under;
    bool _noAnim;

    /// <summary>The open settings window, if any (debug channel).</summary>
    internal static SettingsWindow? Current => _instance;

    SettingsWindow(Registry<SettingsSectionDescriptor> sections)
    {
        _sections = sections;
        InitializeComponent();
        Icon = AppIcon.Render(32);
        Mark.Source = AppIcon.Render(44);
        var order = 0;
        foreach (var s in sections.Items)
        {
            var id = s.Id;
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            var glyph = UiKit.Glyph(s.Glyph, 17, "AccentTextBrush");
            glyph.Width = 20;
            glyph.TextAlignment = TextAlignment.Center;
            glyph.Margin = new Thickness(0, 0, 8, 0);
            glyph.VerticalAlignment = VerticalAlignment.Center;
            _icons.Add(glyph);
            row.Children.Add(glyph);
            row.Children.Add(new TextBlock { Text = s.Title, VerticalAlignment = VerticalAlignment.Center });
            // The app, then its modules, then what it is: a gap says it, no line and no heading.
            var part = s.Order < 30 ? 0 : s.Order < 1000 ? 1 : 2;
            var rb = new RadioButton { Style = (Style)FindResource("NavButton"), Content = row, GroupName = "nav", Margin = new Thickness(0, Nav.Children.Count > 0 && part != order ? 16 : 0, 0, 0) };
            order = part;
            AutomationProperties.SetAutomationId(rb, "settings-nav-" + id);
            AutomationProperties.SetName(rb, s.Title);
            rb.Checked += (_, _) => { Select(id); rb.BringIntoView(); };
            Nav.Children.Add(rb);
            _buttons[id] = rb;
        }
        _under = new VisualBrush(Scroll) { ViewboxUnits = BrushMappingMode.Absolute, Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top, TileMode = TileMode.None };
        Scroll.ScrollChanged += (_, _) => UnderBar();
        MinimizeButton.Click += (_, _) => WindowState = WindowState.Minimized;
        CloseButton.Click += (_, _) => Close();
        KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape && !e.Handled) Close(); };
        // An icon has the accent's color only in the window that is in front.
        Activated += (_, _) => Colored(true);
        Deactivated += (_, _) => Colored(false);
        StateChanged += (_, _) => Frame.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : default; // a maximized borderless window reaches past the screen
        SourceInitialized += (_, _) => ApplyTitleBar();
    }

    void Colored(bool on)
    {
        foreach (var icon in _icons) icon.SetResourceReference(TextBlock.ForegroundProperty, on || _noAnim ? "AccentTextBrush" : "TextTertiaryBrush");
    }

    /// <summary>The toolbar is clear over the top of a page. Once content is under it, it blurs what passes and gets its line.</summary>
    void UnderBar()
    {
        var some = Math.Clamp(Scroll.VerticalOffset / 12, 0, 1);
        Line.Opacity = some;
        var frosted = some > 0 && !ThemeManager.TransparencyIsOff && !_noAnim;
        if (frosted && Frost.Effect is null)
        {
            Frost.Effect = new System.Windows.Media.Effects.BlurEffect { Radius = 24, RenderingBias = System.Windows.Media.Effects.RenderingBias.Performance };
            Frost.Fill = _under;
        }
        if (!frosted && Frost.Effect is not null) { Frost.Effect = null; Frost.Fill = null; }
        _under.Viewbox = new Rect(-24, -24, Math.Max(1, Scroll.ActualWidth + 48), Bar + 32);
        Veil.Opacity = frosted ? 0.8 : 1;
    }

    /// <summary>Shows the single settings window (creating it on first use) and optionally jumps to a section.</summary>
    public static void Show(Registry<SettingsSectionDescriptor> sections, GeneralSettings gs, string? sectionId)
    {
        if (_instance is null)
        {
            var w = new SettingsWindow(sections);
            PropertyChangedEventHandler onTheme = (_, e) => { if (e.PropertyName == nameof(GeneralSettings.Theme)) w.ApplyTitleBar(); };
            gs.PropertyChanged += onTheme;
            w.Closed += (_, _) => { gs.PropertyChanged -= onTheme; _instance = null; };
            _instance = w;
        }
        var win = _instance;
        ((Window)win).Show();
        win.WindowState = WindowState.Normal;
        win.Activate();
        var first = sectionId is not null && win._buttons.ContainsKey(sectionId) ? sectionId : win._sections.Items.FirstOrDefault()?.Id;
        if (first is not null) win._buttons[first].IsChecked = true;
    }

    void Select(string id)
    {
        if (!_views.TryGetValue(id, out var v))
        {
            var d = _sections.Find(id)!;
            try { v = d.Factory(); }
            catch (Exception ex)
            {
                Log.Error($"Settings section '{id}' failed", ex);
                v = Placeholder.Create(Glyphs.Warning, d.Title, L.T("shell.this-section-failed-to-load-see"));
            }
            _views[id] = v;
        }
        if (v.Tag is not Border) // under the toolbar, and only once
        {
            var room = new Border { Padding = new Thickness(0, Bar, 0, 0), Child = v };
            v.Tag = room;
        }
        Scroll.Content = v.Tag;
        Scroll.ScrollToTop();
        PageTitle.Text = _sections.Find(id)!.Title;
        if (IsLoaded && Motion.Enabled && !_noAnim)
            v.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140)) { FillBehavior = FillBehavior.Stop });
    }

    /// <summary>What Windows draws of the frame, for the theme (again when that changes).</summary>
    void ApplyTitleBar()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == 0) return;
        int dark = ThemeManager.IsDark ? 1 : 0;
        Native.DwmSetWindowAttribute(hwnd, 20, ref dark, 4); // DWMWA_USE_IMMERSIVE_DARK_MODE
        int round = 2; // DWMWCP_ROUND
        Native.DwmSetWindowAttribute(hwnd, 33, ref round, 4);
        // Windows 11 tints the sidebar with the desktop behind it (Mica) and costs nothing while it does. Where it cannot, the sidebar has a color of its own.
        int mica = ThemeManager.TransparencyIsOff || ThemeManager.ContrastIsOn ? 1 : 2;
        var behind = mica == 2 && Environment.OSVersion.Version.Build >= 22621 && Native.DwmSetWindowAttribute(hwnd, 38, ref mica, 4) == 0 && !_noAnim;
        if (HwndSource.FromHwnd(hwnd)?.CompositionTarget is { } target) target.BackgroundColor = behind ? Colors.Transparent : ((SolidColorBrush)FindResource("WindowBrush")).Color;
        if (behind) Background = Brushes.Transparent; else SetResourceReference(BackgroundProperty, "WindowBrush");
        Sidebar.SetResourceReference(Border.BackgroundProperty, behind ? "SidebarTintBrush" : "SidebarBrush");
    }

    /// <summary>Snapshot tool: renders off-screen, through <paramref name="save"/>, every section <paramref name="wants"/> by id (and
    /// <c>&lt;id&gt;-end</c>, the bottom of a page taller than the window).</summary>
    internal static void Snapshot(Registry<SettingsSectionDescriptor> sections, Func<string, bool> wants, Action<FrameworkElement, string> save)
    {
        if (!sections.Items.Any(s => wants(s.Id) || wants(s.Id + "-end"))) return;
        var w = new SettingsWindow(sections) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -20000, Top = 0, ShowActivated = false, _noAnim = true };
        w.Show();
        w.Colored(true);
        try
        {
            foreach (var s in sections.Items)
            {
                if (!wants(s.Id) && !wants(s.Id + "-end")) continue;
                w._buttons[s.Id].IsChecked = true;
                w.UpdateLayout();
                if (wants(s.Id)) save((FrameworkElement)w.Content, s.Id);
                if (w.Scroll.ScrollableHeight <= 0 || !wants(s.Id + "-end")) continue;
                w.Scroll.ScrollToEnd(); // tall pages (Game mode segments): a second shot of the bottom
                w.UpdateLayout();
                save((FrameworkElement)w.Content, s.Id + "-end");
                w.Scroll.ScrollToHome();
            }
        }
        finally { w.Close(); }
    }
}
