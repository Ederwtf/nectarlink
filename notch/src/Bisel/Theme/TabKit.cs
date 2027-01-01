using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Bisel.Theme;

/// <summary>What the tabs with one function are built from: the same cards as on Home, large numbers, and large buttons with a word on them.</summary>
internal static class TabKit
{
    /// <summary>A card that fills its place.</summary>
    public static Border Surface(FrameworkElement body, double inset = 18)
    {
        var b = new Border { CornerRadius = PanelMetrics.Card, Padding = new Thickness(inset), Child = body };
        b.SetResourceReference(Border.BackgroundProperty, "CardBrush");
        return b;
    }

    /// <summary>A tab's page: parts beside each other, <see cref="PanelMetrics.Gap"/> apart. A width of 0 takes what is left.</summary>
    public static Grid Page(params (double Width, FrameworkElement Part)[] parts)
    {
        var page = Beside(parts);
        page.Margin = PanelMetrics.Page;
        return page;
    }

    public static Grid Beside(params (double Width, FrameworkElement Part)[] parts)
    {
        var g = new Grid();
        for (var i = 0; i < parts.Length; i++)
        {
            if (i > 0) g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(PanelMetrics.Gap) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = Length(parts[i].Width) });
            Grid.SetColumn(parts[i].Part, i * 2);
            g.Children.Add(parts[i].Part);
        }
        return g;
    }

    public static Grid Stacked(params (double Height, FrameworkElement Part)[] parts)
    {
        var g = new Grid();
        for (var i = 0; i < parts.Length; i++)
        {
            if (i > 0) g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(PanelMetrics.Gap) });
            g.RowDefinitions.Add(new RowDefinition { Height = Length(parts[i].Height) });
            Grid.SetRow(parts[i].Part, i * 2);
            g.Children.Add(parts[i].Part);
        }
        return g;
    }

    static GridLength Length(double v) => v > 0 ? new(v) : new(1, GridUnitType.Star);

    public static TextBlock Number(double size) => new() { FontSize = size, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };

    /// <summary>A large button: an icon on a disc and a word under it.</summary>
    public static ActionTile Tile(string glyph, string text, Action run)
    {
        var tile = new ActionTile(glyph, text);
        tile.Click += (_, _) => run();
        return tile;
    }

    /// <summary>Why a tab has nothing to show, and the one thing to do about it.</summary>
    public static FrameworkElement Nothing(string glyph, string title, string message, string? action = null, Action? run = null)
    {
        var page = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Children = { Placeholder.Create(glyph, title, message) } };
        if (action is null || run is null) return page;
        var button = new Button { Content = action, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 14, 0, 0) };
        button.Click += (_, _) => run();
        page.Children.Add(button);
        return page;
    }
}

/// <summary>A large button with an icon and a word, both of which can change while it shows.</summary>
internal sealed class ActionTile : Button
{
    readonly TextBlock _icon, _word;
    readonly Border _disc;

    public ActionTile(string glyph, string text)
    {
        Style = (Style)Application.Current.FindResource("TileButton");
        _icon = UiKit.Glyph(glyph, 18, "TextPrimaryBrush");
        _icon.HorizontalAlignment = HorizontalAlignment.Center;
        _icon.VerticalAlignment = VerticalAlignment.Center;
        _disc = new Border { Width = 36, Height = 36, CornerRadius = new CornerRadius(18), HorizontalAlignment = HorizontalAlignment.Left, Child = _icon };
        _word = new TextBlock { FontSize = 13, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Bottom };
        Content = new Grid { Children = { _disc, _word } };
        _disc.VerticalAlignment = VerticalAlignment.Top;
        Set(glyph, text);
    }

    /// <param name="on">It is doing what it says: the disc takes the accent.</param>
    public void Set(string glyph, string text, bool on = false)
    {
        (_icon.Text, _word.Text) = (glyph, text);
        _disc.SetResourceReference(Border.BackgroundProperty, on ? "AccentBrush" : "ControlBrush");
        _icon.SetResourceReference(TextBlock.ForegroundProperty, on ? "OnAccentBrush" : "TextPrimaryBrush");
        AutomationProperties.SetName(this, text);
    }
}
