using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Bisel.Core;
using Bisel.Shell;
using Bisel.Theme;

namespace Bisel.Modules.Nectar;

/// <summary>The phone's own tab: its battery large, what can be done with it, and a line of text to send.</summary>
internal sealed class NectarTab : Grid
{
    readonly NectarModule _module;
    readonly BatteryRing _ring = new(140, 9, 34) { HorizontalAlignment = HorizontalAlignment.Center };
    readonly TextBlock _noBattery = UiKit.Glyph(NectarModule.Icon, 64, "TextTertiaryBrush");
    readonly TextBlock _name = new() { FontSize = 17, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock _line = UiKit.Text("");
    readonly Button _next;
    readonly ActionTile _find, _clipboard, _files;
    readonly TextBox _text = new() { MaxLength = 10000, Height = 34, VerticalContentAlignment = VerticalAlignment.Center };
    readonly TextBlock _hint = UiKit.Text(L.T("nectar.send-text.hint"));
    readonly Button _send;
    readonly Grid _live;
    readonly ContentControl _empty = new() { IsTabStop = false, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
    NectarStatus? _told;

    public NectarTab(NectarModule module)
    {
        _module = module;
        Margin = PanelMetrics.Page;

        _noBattery.HorizontalAlignment = HorizontalAlignment.Center;
        _noBattery.VerticalAlignment = VerticalAlignment.Center;
        _line.TextAlignment = TextAlignment.Center;
        _line.FontSize = 13;
        _line.Margin = new Thickness(0, 2, 0, 0);
        AutomationProperties.SetLiveSetting(_line, AutomationLiveSetting.Polite);
        _next = new Button { Style = (Style)Application.Current.FindResource("IconButton"), Content = "\uE76C", ToolTip = L.T("nectar.next-phone"), Margin = new Thickness(2, 0, -8, 0) };
        _next.Click += (_, _) => _module.ShowNext();
        var name = new DockPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 16, 0, 0), MinHeight = 30 };
        DockPanel.SetDock(_next, Dock.Right);
        name.Children.Add(_next);
        name.Children.Add(_name);
        var phone = TabKit.Surface(new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Children = { new Grid { Height = 140, Children = { _noBattery, _ring } }, name, _line },
        });

        _find = TabKit.Tile(NectarModule.RingIcon, L.T("nectar.find"), () => With(_module.Ring));
        _clipboard = TabKit.Tile(Glyphs.Clipboard, L.T("nectar.send-clipboard"), () => With(_module.SendClipboard));
        _files = TabKit.Tile(Glyphs.Folder, L.T("nectar.send-files"), () => With(_module.Choose));
        var open = TabKit.Tile("\uE8A7", L.T("nectar.open"), _module.OpenNectar);

        _send = new Button { Style = (Style)Application.Current.FindResource("IconButton"), Content = "\uE724", ToolTip = L.T("nectar.send"), Width = 34, Height = 34, Margin = new Thickness(6, 0, -4, 0) };
        _send.Click += (_, _) => SendText();
        AutomationProperties.SetName(_text, L.T("nectar.send-text"));
        _text.TextChanged += (_, _) => SyncText();
        _text.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; SendText(); } };
        _hint.IsHitTestVisible = false;
        _hint.VerticalAlignment = VerticalAlignment.Center;
        _hint.TextWrapping = TextWrapping.NoWrap;
        _hint.Margin = new Thickness(17, 0, 8, 0);
        var box = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
        DockPanel.SetDock(_send, Dock.Right);
        box.Children.Add(_send);
        box.Children.Add(new Grid { Children = { _text, _hint } });
        var title = UiKit.Text(L.T("nectar.send-text"));
        title.FontWeight = FontWeights.SemiBold;
        var drag = UiKit.Text(L.T("nectar.drag-files"), "Muted");
        drag.Margin = new Thickness(0, 8, 0, 0);
        var text = TabKit.Surface(new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { title, box, drag } }, 16);

        _live = TabKit.Beside((236, phone), (0, TabKit.Stacked(
            (0, TabKit.Beside((0, _find), (0, _clipboard))),
            (0, TabKit.Beside((0, _files), (0, open))),
            (116, text))));
        Children.Add(_live);
        Children.Add(_empty);
        SyncText();
        UiKit.Watch(this, module.State, Refresh, nameof(NectarState.Phone), nameof(NectarState.Phones), nameof(NectarState.Status), nameof(NectarState.Said));
    }

    void With(Action<NectarPhone> run) { if (_module.State.Phone is { } p) run(p); }

    void SyncText()
    {
        _hint.Visibility = _text.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        _send.IsEnabled = _text.IsEnabled && !string.IsNullOrWhiteSpace(_text.Text);
    }

    async void SendText()
    {
        if (_module.State.Phone is not { } p || string.IsNullOrWhiteSpace(_text.Text)) return;
        var said = _text.Text;
        // Gone only once the phone has it, and only if nothing else was written meanwhile.
        if (await _module.SendText(p, said) && _text.Text == said) _text.Clear();
    }

    void Refresh()
    {
        var s = _module.State;
        var phone = s.Status == NectarStatus.Ready ? s.Phone : null;
        _live.Visibility = phone is null ? Visibility.Collapsed : Visibility.Visible;
        _empty.Visibility = phone is null ? Visibility.Visible : Visibility.Collapsed;
        if (phone is null)
        {
            if (_told != s.Status) _empty.Content = Nothing(s.Status);
            _told = s.Status;
            return;
        }
        _told = null;
        _name.Text = phone.Name;
        _name.ToolTip = phone.Name;
        _next.Visibility = s.Phones.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
        _line.Text = s.Said.Length > 0 ? s.Said : NectarText.Line(phone, DateTimeOffset.Now);
        _ring.Visibility = phone.Battery is null ? Visibility.Collapsed : Visibility.Visible;
        _noBattery.Visibility = phone.Battery is null ? Visibility.Visible : Visibility.Collapsed;
        if (phone.Battery is { } level) _ring.Show(new PeekGauge(level, phone.Charging, L.T("nectar.battery-of", phone.Name, level)), sweep: false);
        _ring.Opacity = phone.Online ? 1 : 0.5;
        _find.Set(NectarModule.RingIcon, phone.Ringing ? L.T("nectar.stop-ringing") : L.T("nectar.find"), phone.Ringing);
        _find.IsEnabled = _clipboard.IsEnabled = _files.IsEnabled = _text.IsEnabled = phone.Online;
        SyncText();
    }

    FrameworkElement Nothing(NectarStatus status) => status switch
    {
        NectarStatus.Looking => TabKit.Nothing(NectarModule.Icon, "", L.T("nectar.looking")),
        NectarStatus.NoPhone => TabKit.Nothing(NectarModule.Icon, L.T("nectar.no-phone"), "", L.T("nectar.open"), _module.OpenNectar),
        _ => TabKit.Nothing(NectarModule.Icon, L.T("nectar.closed"), L.T("nectar.how.hint"), L.T("nectar.how"), _module.OpenSettings),
    };
}
