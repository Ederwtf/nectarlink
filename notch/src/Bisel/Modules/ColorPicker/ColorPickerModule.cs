using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Bisel.Core;
using Bisel.Theme;

namespace Bisel.Modules.ColorPicker;

public sealed class ColorPickerSettings { public List<string> Recent { get; set; } = []; }

/// <summary>
/// Eyedropper tab and card: pick a color anywhere on screen, its hex code goes to the clipboard and into a short list of recent colors.
/// Costs nothing until a pick starts (see <see cref="ScreenPick"/>).
/// </summary>
public sealed class ColorPickerModule : INotchModule
{
    const string Id = "colorpicker";
    const int Max = 14, OnCard = 6; // two rows of swatches in the tab, one on the card

    ModuleContext _ctx = null!;
    ColorPickerSettings _s = null!;
    event Action? Changed;

    public void Initialize(ModuleContext ctx)
    {
        _ctx = ctx;
        _s = ctx.Settings.Get<ColorPickerSettings>(Id);
        if (ctx.Settings.ReadOnly) _s = new() { Recent = ["#4ADE80", "#1ED760", "#FF0000", "#3B82F6", "#F59E0B"] }; // snapshot run: demo colors
        ctx.Cards.Register(new CardDescriptor(Id, L.T("colorpicker.color-picker"), 27, Card, DefaultVisible: false));
        ctx.Tabs.Register(new TabDescriptor(Id, L.T("colorpicker.name"), "\uEF3C", 64, () => new ColorPickerTab(() => _s.Recent, Pick, Use, hex => Copy(hex), refresh => Changed += refresh)));
    }

    void Pick()
    {
        if (_ctx.Settings.ReadOnly || ScreenPick.Active) return;
        _ctx.Shell.ClosePanel(); // out of the way, so what is under the notch can be picked too
        _ctx.Hotkeys.Register(ModifierKeys.None, Key.Escape, ScreenPick.Cancel);
        ScreenPick.Start(c =>
        {
            _ctx.Hotkeys.Unregister(ModifierKeys.None, Key.Escape);
            if (c is { } color) Use(ScreenPick.Hex(color));
        });
    }

    /// <summary>Copies the hex code and moves it to the front of the recent list.</summary>
    void Use(string hex)
    {
        Copy(hex);
        _s.Recent.Remove(hex);
        _s.Recent.Insert(0, hex);
        if (_s.Recent.Count > Max) _s.Recent.RemoveRange(Max, _s.Recent.Count - Max);
        if (!_ctx.Settings.ReadOnly) _ctx.Settings.Save(Id, _s);
        Changed?.Invoke();
    }

    void Copy(string code)
    {
        if (_ctx.Settings.ReadOnly) return;
        try { System.Windows.Clipboard.SetText(code); }
        catch (Exception ex) { Log.Warn("Color copy failed", ex); }
    }

    /// <summary>Null for what is no color: the settings file can be edited by hand.</summary>
    internal static Color? Parse(string hex)
    {
        try { return (Color)ColorConverter.ConvertFromString(hex); }
        catch (Exception ex) when (ex is FormatException or NotSupportedException or NullReferenceException) { return null; }
    }

    /// <summary>Black reads better on it than white (relative luminance, as WCAG has it).</summary>
    internal static bool Light(Color c)
    {
        static double Linear(byte v) { var x = v / 255.0; return x <= 0.04045 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4); }
        return 0.2126 * Linear(c.R) + 0.7152 * Linear(c.G) + 0.0722 * Linear(c.B) > 0.179;
    }

    /// <summary>The color in the notations of CSS.</summary>
    internal static IEnumerable<(string Name, string Code)> Codes(Color c)
    {
        yield return (L.T("colorpicker.hex"), ScreenPick.Hex(c));
        yield return (L.T("colorpicker.rgb"), $"rgb({c.R}, {c.G}, {c.B})");
        double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0, max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min, l = (max + min) / 2;
        var h = d == 0 ? 0 : max == r ? (g - b) / d + (g < b ? 6 : 0) : max == g ? (b - r) / d + 2 : (r - g) / d + 4;
        var s = d == 0 ? 0 : d / (1 - Math.Abs(2 * l - 1));
        yield return (L.T("colorpicker.hsl"), $"hsl({Math.Round(h * 60) % 360:0}, {s * 100:0}%, {l * 100:0}%)");
    }

    FrameworkElement Card()
    {
        var label = new StackPanel { Orientation = Orientation.Horizontal };
        var glyph = UiKit.Glyph("", 13, "TextPrimaryBrush");
        glyph.VerticalAlignment = VerticalAlignment.Center;
        glyph.Margin = new Thickness(0, 0, 8, 0);
        label.Children.Add(glyph);
        label.Children.Add(new TextBlock { Text = L.T("colorpicker.pick-a-color"), FontSize = 12 });
        var pick = new Button { Content = label, ToolTip = L.T("colorpicker.left-click-picks-right-click-or.tip") };
        pick.Click += (_, _) => { Pick(); };

        var recent = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
        var empty = UiKit.Text(L.T("colorpicker.picked-colors-show-up-here-click"), "Muted");
        empty.Margin = new Thickness(0, 10, 0, 0);

        var root = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        root.Children.Add(pick);
        root.Children.Add(recent);
        root.Children.Add(empty);

        void Refresh()
        {
            recent.Children.Clear();
            foreach (var hex in _s.Recent.Take(OnCard)) if (Swatch(hex) is { } s) recent.Children.Add(s);
            recent.Visibility = recent.Children.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            empty.Visibility = recent.Children.Count > 0 ? Visibility.Collapsed : Visibility.Visible;
        }
        Changed += Refresh;
        Refresh();
        return root;
    }

    UIElement? Swatch(string hex)
    {
        if (Parse(hex) is not { } c) return null;
        var fill = new SolidColorBrush(c);
        fill.Freeze();
        var b = new Border { Width = 22, Height = 22, CornerRadius = new CornerRadius(6), Margin = new Thickness(0, 0, 5, 0), Background = fill, BorderThickness = new Thickness(1), Cursor = Cursors.Hand, ToolTip = L.T("colorpicker.copy.tip", hex) };
        b.SetResourceReference(Border.BorderBrushProperty, "StrokeBrush");
        b.MouseEnter += (_, _) => b.SetResourceReference(Border.BorderBrushProperty, "TextPrimaryBrush");
        b.MouseLeave += (_, _) => b.SetResourceReference(Border.BorderBrushProperty, "StrokeBrush");
        b.MouseLeftButtonUp += (_, _) => Use(hex);
        return b;
    }
}
