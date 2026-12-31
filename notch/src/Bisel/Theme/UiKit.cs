using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace Bisel.Theme;

/// <summary>Code-side helpers for building consistent panels and settings sections without repeating XAML.</summary>
public static class UiKit
{
    static T Res<T>(string key) => (T)Application.Current.FindResource(key);

    /// <summary>Text with one of the named styles: Title, Caption, Muted.</summary>
    public static TextBlock Text(string text, string style = "Caption") =>
        new() { Text = text, Style = Res<Style>(style), TextWrapping = TextWrapping.Wrap };

    public static TextBlock Glyph(string glyph, double size = 16, string brushKey = "TextSecondaryBrush")
    {
        var t = new TextBlock { Text = glyph, Style = Res<Style>("Glyph"), FontSize = size };
        t.SetResourceReference(TextBlock.ForegroundProperty, brushKey);
        return t;
    }

    /// <summary>A line icon drawn on a 16 px grid (<see cref="Glyphs.Earbud"/>), in the Segoe Fluent style, at <paramref name="size"/>.</summary>
    public static System.Windows.Shapes.Path LineIcon(Geometry? icon, double size = 16, string brushKey = "TextSecondaryBrush")
    {
        var p = new System.Windows.Shapes.Path
        {
            Data = icon, Width = 16, Height = 16, StrokeThickness = 1, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round, VerticalAlignment = VerticalAlignment.Center, LayoutTransform = new ScaleTransform(size / 16, size / 16),
        };
        p.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, brushKey);
        return p;
    }

    /// <summary>A row of choices, one of them chosen.</summary>
    internal static SegmentedControl Segments(IReadOnlyList<string> choices, int selected, Action<int> choose, IReadOnlyList<string>? names = null) => new(choices, selected, choose, names);

    /// <summary>A slider with its value beside it, or with a word at each end. <paramref name="set"/> runs on every step of a drag.</summary>
    public static FrameworkElement SliderBox(int min, int max, int step, int value, Action<int> set, string unit, string? low = null, string? high = null)
    {
        var slider = new Slider { Minimum = min, Maximum = max, Value = value, Width = 180, SmallChange = step, LargeChange = step * 5, TickFrequency = step, IsSnapToTickEnabled = true, VerticalAlignment = VerticalAlignment.Center };
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        if (low is not null && high is not null)
        {
            slider.ValueChanged += (_, e) => set((int)e.NewValue);
            foreach (var (word, left) in new[] { (low, true), (high, false) })
            {
                var end = Text(word);
                end.VerticalAlignment = VerticalAlignment.Center;
                end.Margin = left ? new Thickness(0, 0, 10, 0) : new Thickness(10, 0, 0, 0);
                if (!left) row.Children.Add(slider);
                row.Children.Add(end);
            }
            return row;
        }
        var label = new TextBlock { Width = 60, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Text = $"{value} {unit}" };
        slider.ValueChanged += (_, e) => { var v = (int)e.NewValue; label.Text = $"{v} {unit}"; set(v); };
        row.Children.Add(slider);
        row.Children.Add(label);
        return row;
    }

    /// <summary>A settings row: label and optional hint on the left, control on the right.</summary>
    public static Grid Row(string label, string? hint, FrameworkElement control) => CreateRow(label, hint, control, grouped: false);

    /// <summary>A padded row for a SettingsGroup, with readable secondary text.</summary>
    public static Grid SettingsRow(string label, string? hint, FrameworkElement control) => CreateRow(label, hint, control, grouped: true);

    /// <summary>Changes the hint of a row made by <see cref="Row"/> or <see cref="SettingsRow"/> with a hint.</summary>
    public static void SetRowHint(Grid row, string hint)
    {
        if (row.Children[0] is StackPanel { Children.Count: > 1 } left && left.Children[1] is TextBlock t) t.Text = hint;
    }

    static Grid CreateRow(string label, string? hint, FrameworkElement control, bool grouped)
    {
        var g = new Grid { Margin = grouped ? new Thickness(12, 8, 12, 8) : new Thickness(0, 0, 0, 16), MinHeight = grouped ? 28 : 0 };
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 24, 0) };
        left.Children.Add(new TextBlock { Text = label, FontSize = 13 });
        if (hint is not null) left.Children.Add(new TextBlock { Text = hint, Style = Res<Style>(grouped ? "Caption" : "Muted"), FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });
        control.VerticalAlignment = VerticalAlignment.Center;
        // The row's label names its control, and the unnamed inputs of a small group (a slider next to its value, a box next to its button).
        if (string.IsNullOrEmpty(AutomationProperties.GetName(control))) AutomationProperties.SetName(control, label);
        if (control is Panel group)
            foreach (var input in group.Children.OfType<Control>())
                if (input is System.Windows.Controls.Primitives.RangeBase or System.Windows.Controls.Primitives.TextBoxBase or PasswordBox or ComboBox
                    && string.IsNullOrEmpty(AutomationProperties.GetName(input))) AutomationProperties.SetName(input, label);
        Grid.SetColumn(control, 1);
        g.Children.Add(left);
        g.Children.Add(control);
        return g;
    }

    /// <summary>Rounded settings group with inset separators. Rows own their padding.</summary>
    public static StackPanel SettingsGroup(IEnumerable<FrameworkElement> rows, string? title = null, string? footer = null)
    {
        var outer = new StackPanel { Margin = new Thickness(0, 0, 0, 20) };
        if (title is not null)
        {
            var heading = Text(title, "Title");
            heading.FontSize = 13;
            heading.Margin = new Thickness(12, 0, 0, 8);
            outer.Children.Add(heading);
        }
        var content = new StackPanel();
        foreach (var row in rows)
        {
            if (content.Children.Count > 0)
            {
                var separator = new Border { Height = 1, Margin = new Thickness(12, 0, 12, 0) };
                separator.SetResourceReference(Border.BackgroundProperty, "StrokeBrush");
                content.Children.Add(separator);
            }
            content.Children.Add(row);
        }
        var box = new Border { CornerRadius = new CornerRadius(12), Child = content };
        box.SetResourceReference(Border.BackgroundProperty, "CardBrush");
        outer.Children.Add(box);
        if (footer is not null)
        {
            var note = Text(footer);
            note.FontSize = 11;
            note.Margin = new Thickness(12, 8, 12, 0);
            outer.Children.Add(note);
        }
        return outer;
    }

    public static TextBlock SettingsIntro(string text) => new()
    {
        Text = text, Style = Res<Style>("Caption"),
        TextWrapping = TextWrapping.Wrap, Margin = new Thickness(12, 0, 12, 20)
    };

    /// <summary>One-way binding from <paramref name="source"/>.<paramref name="path"/> (no DataContext needed). Works for elements, Runs and brushes.</summary>
    public static T Bind<T>(T target, DependencyProperty property, object source, string path, IValueConverter? converter = null) where T : DependencyObject
    {
        BindingOperations.SetBinding(target, property, new Binding(path) { Source = source, Mode = BindingMode.OneWay, Converter = converter });
        return target;
    }

    /// <summary>Visible while the bool property <paramref name="path"/> of <paramref name="source"/> is true, otherwise Collapsed.</summary>
    public static T BindVisible<T>(T target, object source, string path) where T : UIElement =>
        Bind(target, UIElement.VisibilityProperty, source, path, Res<IValueConverter>("BoolToVis"));

    // Holds a view's handlers, so they live exactly as long as the view.
    static readonly DependencyProperty WatchesProperty = DependencyProperty.RegisterAttached("Watches", typeof(List<Delegate>), typeof(UiKit));

    /// <summary>Runs <paramref name="update"/> now and whenever one of <paramref name="paths"/> of <paramref name="source"/> changes.
    /// The source never keeps the view alive: a segment view can be thrown away.</summary>
    public static T Watch<T>(T view, INotifyPropertyChanged source, Action update, params string[] paths) where T : DependencyObject
    {
        EventHandler<PropertyChangedEventArgs> changed = (_, e) => { if (paths.Contains(e.PropertyName)) update(); };
        if (view.GetValue(WatchesProperty) is not List<Delegate> watches) view.SetValue(WatchesProperty, watches = []);
        watches.Add(changed);
        PropertyChangedEventManager.AddHandler(source, changed, "");
        update();
        return view;
    }

    public static CheckBox Toggle() => new() { Style = Res<Style>("ToggleSwitch") };

    /// <summary>A toggle switch showing <paramref name="value"/>; <paramref name="set"/> is called on every change.</summary>
    public static CheckBox Toggle(bool value, Action<bool> set)
    {
        var t = Toggle();
        t.IsChecked = value;
        t.Checked += (_, _) => set(true);
        t.Unchecked += (_, _) => set(false);
        return t;
    }

    /// <summary>Vertical page container with standard padding for a settings section.</summary>
    public static StackPanel Page(string title)
    {
        // The title is in the window's toolbar; the page starts with its first group.
        var p = new StackPanel { Margin = new Thickness(20, 8, 20, 24), MaxWidth = 720 };
        AutomationProperties.SetName(p, title);
        return p;
    }
}
