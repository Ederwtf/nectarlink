using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using Bisel.Core;

namespace Bisel.Theme;

/// <summary>
/// Two sets of colors. The app's own (Settings) follow Windows' light or dark mode. The notch's are <see cref="NotchLook"/>: light on black and on dark glass,
/// dark only on light glass. The notch's sit in a dictionary merged into each covered window and into the menus and tooltips opened from one, so everything
/// refers to the same keys, always with DynamicResource, and a change is live.
/// </summary>
public static class ThemeManager
{
    const string Palette = "pack://application:,,,/Bisel;component/Theme/Theme.";

    /// <summary>In a look's dictionary, so an element can tell that it sits in a covered window or pop-up. True: the look is light.</summary>
    internal const string LookKey = "NotchLook";

    static bool? _dark;
    static string _accentText = "";
    /// <summary>The app's own appearance: Settings and what Bisel exports.</summary>
    public static bool IsDark => _dark ?? true;
    /// <summary>The accent as chosen, before any lift for contrast.</summary>
    public static Color Accent { get; private set; } = Color.FromRgb(0x0A, 0x84, 0xFF);

    /// <summary>The look an element has merged now.</summary>
    static readonly DependencyProperty WornProperty = DependencyProperty.RegisterAttached("Worn", typeof(ResourceDictionary), typeof(ThemeManager));
    /// <summary>The window's glass is light now.</summary>
    static readonly DependencyProperty LightProperty = DependencyProperty.RegisterAttached("Light", typeof(bool), typeof(ThemeManager), new(false));

    static readonly List<WeakReference<Window>> Covered = [];
    static bool _popups, _watching;

    /// <summary>Checks only: stand in for Windows' contrast theme and Transparency effects settings (null: ask Windows).</summary>
    internal static bool? ContrastOverride, TransparencyOffOverride;

    /// <summary>Windows' Transparency effects is off, or a contrast theme is on: the glass gives way to black for both.</summary>
    internal static bool TransparencyIsOff => TransparencyOffOverride ?? Personalize("EnableTransparency") == 0;
    internal static bool ContrastIsOn => ContrastOverride ?? SystemParameters.HighContrast;
    /// <summary>Windows' transparency or contrast setting may have changed.</summary>
    internal static event Action? WindowsChanged;

    public static void Apply(GeneralSettings gs)
    {
        var res = Application.Current.Resources;
        var dark = gs.Theme switch { ThemeChoice.Dark => true, ThemeChoice.Light => false, _ => !SystemUsesLightTheme() };
        if (_dark != dark)
        {
            _dark = dark;
            var dict = new ResourceDictionary { Source = new Uri(Palette + (dark ? "Dark" : "Light") + ".xaml") };
            if (res.MergedDictionaries.Count > 0 && res.MergedDictionaries[0].Source?.OriginalString.Contains("Theme.") == true) res.MergedDictionaries[0] = dict;
            else res.MergedDictionaries.Insert(0, dict);
        }
        _accentText = gs.AccentColor ?? "";
        Accent = Parse(_accentText) ?? WindowsAccent() ?? Color.FromRgb(0x0A, 0x84, 0xFF);
        foreach (var (key, brush) in AccentBrushes(Accent, dark ? Color.FromRgb(0x1E, 0x1E, 0x20) : Colors.White, dark)) res[key] = brush;
        NotchLook.Forget();
        foreach (var r in Covered)
            if (r.TryGetTarget(out var w)) Dress(w, NotchLook.For((bool)w.GetValue(LightProperty)));
    }

    /// <summary>The accent's brushes. As text and as a glyph it is lifted until it reads on <paramref name="under"/>; as a fill it stays what was chosen.</summary>
    internal static IEnumerable<(string Key, Brush Value)> AccentBrushes(Color accent, Color under, bool dark)
    {
        var on = Contrast.Ratio(Colors.White, accent) >= 3 ? Colors.White : Color.FromRgb(0x0B, 0x0B, 0x0D);
        var read = Contrast.Lifted(accent, [under], !dark);
        yield return ("AccentBrush", Frozen(accent));
        yield return ("AccentTextBrush", Frozen(read));
        yield return ("AccentHoverBrush", Frozen(Mix(accent, dark ? Colors.White : Colors.Black, 0.14)));
        yield return ("AccentSoftBrush", Frozen(Color.FromArgb(0x3D, accent.R, accent.G, accent.B)));
        yield return ("OnAccentBrush", Frozen(on));
        yield return ("ToggleKnobOnBrush", Frozen(Colors.White));
        yield return ("SelectedGlyphBrush", Frozen(read));
        yield return ("FocusBrush", Frozen(Color.FromArgb(0x99, read.R, read.G, read.B)));
    }

    /// <summary>Marks a window as part of the notch: it wears the notch's look, now and after every change.</summary>
    public static void Cover(Window w)
    {
        if (!_popups)
        {
            // Menus and tooltips live outside their window's resource tree: they take the look of what they open from.
            _popups = true;
            EventManager.RegisterClassHandler(typeof(ContextMenu), ContextMenu.OpenedEvent, new RoutedEventHandler((s, _) => DressPopup((ContextMenu)s, ((ContextMenu)s).PlacementTarget)));
            EventManager.RegisterClassHandler(typeof(ToolTip), ToolTip.OpenedEvent, new RoutedEventHandler((s, _) => DressPopup((ToolTip)s, ((ToolTip)s).PlacementTarget)));
        }
        if (!_watching)
        {
            _watching = true;
            SystemParameters.StaticPropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(SystemParameters.HighContrast)) Application.Current?.Dispatcher.BeginInvoke(RefreshWindows);
            };
        }
        Covered.RemoveAll(r => !r.TryGetTarget(out _));
        Covered.Add(new(w));
        Dress(w, NotchLook.For(false));
    }

    /// <summary>The window's glass is light, so what is on it is dark, or the other way round.</summary>
    internal static void Turn(Window w, bool light)
    {
        w.SetValue(LightProperty, light);
        Dress(w, NotchLook.For(light));
    }

    internal static void RefreshWindows() => WindowsChanged?.Invoke();

    static void DressPopup(FrameworkElement popup, UIElement? from) =>
        Dress(popup, (from as FrameworkElement)?.TryFindResource(LookKey) is bool light ? NotchLook.For(light) : null);

    static void Dress(FrameworkElement e, ResourceDictionary? look)
    {
        var worn = (ResourceDictionary?)e.GetValue(WornProperty);
        if (worn == look) return;
        var merged = e.Resources.MergedDictionaries;
        var at = worn is null ? -1 : merged.IndexOf(worn);
        if (look is null) { if (at >= 0) merged.RemoveAt(at); }
        else if (at >= 0) merged[at] = look; // one swap, so the tree is recolored once
        else merged.Add(look);
        e.SetValue(WornProperty, look);
    }

    /// <summary><c>a + (b - a) × t</c> per sRGB channel.</summary>
    public static Color Mix(Color a, Color b, double t)
    {
        byte M(byte x, byte y) => (byte)Math.Round(x + (y - x) * t, MidpointRounding.AwayFromZero);
        return Color.FromRgb(M(a.R, b.R), M(a.G, b.G), M(a.B, b.B));
    }

    internal static SolidColorBrush Frozen(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }

    static Color? Parse(string text)
    {
        if (text.Length == 0) return null;
        try { return (Color)ColorConverter.ConvertFromString(text); } catch { return null; }
    }

    static bool SystemUsesLightTheme() => Personalize("AppsUseLightTheme") is { } v && v != 0;

    static Color? WindowsAccent()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM");
            return k?.GetValue("AccentColor") is int abgr ? Color.FromRgb((byte)abgr, (byte)(abgr >> 8), (byte)(abgr >> 16)) : null;
        }
        catch { return null; }
    }

    static int? Personalize(string name)
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return k?.GetValue(name) as int?;
        }
        catch { return null; }
    }
}
