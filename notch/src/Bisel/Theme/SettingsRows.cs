using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace Bisel.Theme;

/// <summary>The rows of one settings group (<see cref="UiKit.SettingsGroup"/>), with a line between two of them. Keep it to change the rows later.</summary>
public sealed class SettingsRows : StackPanel, IEnumerable<FrameworkElement>
{
    public void Add(FrameworkElement row)
    {
        if (Children.Count > 0)
        {
            var line = new Border { Height = 1, Margin = new Thickness(12, 0, 12, 0) };
            line.SetResourceReference(Border.BackgroundProperty, "StrokeBrush");
            line.SetBinding(VisibilityProperty, new Binding(nameof(Visibility)) { Source = row }); // a hidden row takes its line along
            Children.Add(line);
        }
        Children.Add(row);
    }

    public void Set(IEnumerable<FrameworkElement> rows)
    {
        FrameworkElement[] all = [.. rows];
        Children.Clear();
        foreach (var row in all) Add(row);
    }

    public IEnumerator<FrameworkElement> GetEnumerator() => Children.OfType<FrameworkElement>().GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
