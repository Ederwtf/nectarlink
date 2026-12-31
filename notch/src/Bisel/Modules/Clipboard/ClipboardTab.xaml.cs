using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Bisel.Core;
using Bisel.Theme;

namespace Bisel.Modules.Clipboard;

public partial class ClipboardTab : UserControl
{
    readonly ClipboardModule _module;
    readonly ClipboardState _state;

    internal ClipboardTab(ClipboardModule module, ClipboardState state)
    {
        _module = module;
        _state = state;
        InitializeComponent();
        DataContext = state;
        ClipFilter[] kinds = [ClipFilter.All, ClipFilter.Text, ClipFilter.Code, ClipFilter.Images];
        Filters.Content = UiKit.Segments([L.T("clipboard.all"), L.T("clipboard.text"), L.T("clipboard.code"), L.T("clipboard.images")], Array.IndexOf(kinds, state.Filter), i => state.Filter = kinds[i]);
    }

    static ClipEntry? Entry(object sender) => (sender as FrameworkElement)?.DataContext as ClipEntry;

    void OnRowClick(object sender, MouseButtonEventArgs e) { if (Entry(sender) is { } en) _module.CopyAgain(en); }
    void OnRowLoaded(object sender, RoutedEventArgs e) { if (sender is Border b && Entry(b) is { } en) b.ContextMenu ??= _module.RowMenu(en); }
    void OnCopy(object sender, RoutedEventArgs e) { if (Entry(sender) is { } en) _module.CopyAgain(en); }
    void OnPin(object sender, RoutedEventArgs e) { if (Entry(sender) is { } en) _module.TogglePin(en); }
    void OnRemove(object sender, RoutedEventArgs e) { if (Entry(sender) is { } en) _module.Remove(en); }
    void OnClear(object sender, RoutedEventArgs e) => _module.Clear();
}
