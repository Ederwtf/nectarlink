using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Bisel.Core;
using Bisel.Theme;

namespace Bisel.Modules.ColorPicker;

/// <summary>The color picker's own tab: the last color large, its code in three notations to copy, and the ones before it.</summary>
internal sealed class ColorPickerTab : Grid
{
    readonly Border _large = new() { CornerRadius = PanelMetrics.Card, BorderThickness = new Thickness(1) };
    readonly TextBlock _hex = TabKit.Number(26);
    readonly StackPanel _codes = new();
    readonly WrapPanel _recent = new() { Margin = new Thickness(-3, 8, -3, 0) };
    readonly FrameworkElement _live, _empty;

    readonly Func<IReadOnlyList<string>> _colors;
    readonly Action<string> _use, _copy;

    public ColorPickerTab(Func<IReadOnlyList<string>> colors, Action pick, Action<string> use, Action<string> copy, Action<Action> changed)
    {
        (_colors, _use, _copy) = (colors, use, copy);
        Margin = PanelMetrics.Page;
        _large.SetResourceReference(Border.BorderBrushProperty, "StrokeBrush");
        _hex.HorizontalAlignment = HorizontalAlignment.Center;
        _hex.VerticalAlignment = VerticalAlignment.Center;
        _large.Child = _hex;

        var again = Pick(pick);
        var title = UiKit.Text(L.T("colorpicker.recent"));
        title.FontWeight = FontWeights.SemiBold;
        var codes = TabKit.Surface(_codes, 12);
        var recent = TabKit.Surface(new StackPanel { Children = { title, _recent } }, 16);
        _live = TabKit.Beside((236, TabKit.Stacked((0, _large), (40, again))), (0, TabKit.Stacked((150, codes), (0, recent))));
        var nothing = (StackPanel)TabKit.Nothing("\uEF3C", "", L.T("colorpicker.picked-colors-show-up-here-click"));
        var first = Pick(pick);
        first.HorizontalAlignment = HorizontalAlignment.Center;
        first.Margin = new Thickness(0, 14, 0, 0);
        nothing.Children.Add(first);
        _empty = nothing;
        Children.Add(_live);
        Children.Add(_empty);
        changed(Refresh);
        Refresh();
    }

    static Button Pick(Action pick)
    {
        var b = new Button { Style = (Style)Application.Current.FindResource("AccentButton"), Content = L.T("colorpicker.pick-a-color"), ToolTip = L.T("colorpicker.left-click-picks-right-click-or.tip"), MinHeight = 32, VerticalAlignment = VerticalAlignment.Stretch };
        b.Click += (_, _) => pick();
        return b;
    }

    void Refresh()
    {
        var known = _colors().Select(h => (Hex: h, Color: ColorPickerModule.Parse(h))).Where(x => x.Color is not null).Select(x => (x.Hex, Color: x.Color!.Value)).ToList();
        _live.Visibility = known.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        _empty.Visibility = known.Count > 0 ? Visibility.Collapsed : Visibility.Visible;
        _codes.Children.Clear();
        _recent.Children.Clear();
        if (known.Count == 0) return;
        var (hex, c) = known[0];
        _large.Background = Fill(c);
        _hex.Text = hex;
        _hex.Foreground = ColorPickerModule.Light(c) ? Brushes.Black : Brushes.White;
        foreach (var (name, code) in ColorPickerModule.Codes(c)) _codes.Children.Add(Code(name, code));
        foreach (var (h, color) in known) _recent.Children.Add(Swatch(h, color));
    }

    /// <summary>One notation: a press copies it.</summary>
    FrameworkElement Code(string name, string code)
    {
        var label = UiKit.Text(name);
        label.Width = 44;
        label.VerticalAlignment = VerticalAlignment.Center;
        var text = new TextBlock { Text = code, FontSize = 14, FontWeight = FontWeights.Medium, VerticalAlignment = VerticalAlignment.Center };
        var copy = new Button { Style = (Style)Application.Current.FindResource("IconButton"), Content = Glyphs.Clipboard, ToolTip = L.T("colorpicker.copy.tip", code) };
        copy.Click += (_, _) => { _copy(code); copy.Content = Glyphs.Accept; };
        copy.MouseLeave += (_, _) => copy.Content = Glyphs.Clipboard;
        DockPanel.SetDock(label, Dock.Left);
        DockPanel.SetDock(copy, Dock.Right);
        return new DockPanel { Height = 42, Margin = new Thickness(8, 0, 2, 0), Children = { label, copy, text } };
    }

    Button Swatch(string hex, Color c)
    {
        var dot = new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(17), Background = Fill(c), BorderThickness = new Thickness(1) };
        dot.SetResourceReference(Border.BorderBrushProperty, "StrokeStrongBrush");
        var b = new Button { Style = (Style)Application.Current.FindResource("PlainButton"), Content = dot, Margin = new Thickness(3), Cursor = Cursors.Hand, ToolTip = L.T("colorpicker.copy.tip", hex) };
        AutomationProperties.SetName(b, hex);
        b.Click += (_, _) => _use(hex);
        return b;
    }

    static SolidColorBrush Fill(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
}
