using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Win32;
using Bisel.Core;
using Bisel.Shell;
using Bisel.Theme;
using Bisel.Theme.Liquid;

namespace Bisel.Modules.Nectar;

/// <summary>The phone on Home: its battery, how it is connected, and three things to do with it.</summary>
internal sealed class NectarCard : Grid
{
    readonly NectarModule _module;
    readonly BatteryRing _ring = new(44, 4, 13);
    readonly TextBlock _name = new() { FontSize = 15, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
    readonly TextBlock _line = UiKit.Text("");
    readonly Border _noBattery = new() { Width = 44, Height = 44, CornerRadius = new CornerRadius(22) };
    readonly ToggleButton _find;
    readonly Button _clipboard, _files;
    readonly DockPanel _live = new() { LastChildFill = true };
    readonly ContentControl _empty = new() { IsTabStop = false, VerticalAlignment = VerticalAlignment.Center };

    public NectarCard(NectarModule module)
    {
        _module = module;
        _noBattery.SetResourceReference(Border.BackgroundProperty, "ControlBrush");
        var glyph = UiKit.Glyph(NectarModule.Icon, 20);
        glyph.HorizontalAlignment = HorizontalAlignment.Center;
        glyph.VerticalAlignment = VerticalAlignment.Center;
        _noBattery.Child = glyph;
        _line.TextWrapping = TextWrapping.NoWrap;
        _line.TextTrimming = TextTrimming.CharacterEllipsis;
        AutomationProperties.SetLiveSetting(_line, AutomationLiveSetting.Polite);

        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0), Children = { _name, _line } };
        var top = new DockPanel { VerticalAlignment = VerticalAlignment.Center };
        var gauge = new Grid { Children = { _noBattery, _ring } };
        top.Children.Add(gauge);
        top.Children.Add(words);

        _find = new ToggleButton { Style = (Style)Application.Current.FindResource("RoundToggle"), Content = NectarModule.RingIcon };
        _find.Click += (_, _) => { _find.IsChecked = _module.State.Phone?.Ringing == true; if (_module.State.Phone is { } p) _module.Ring(p); };
        _clipboard = Round(Glyphs.Clipboard, L.T("nectar.send-clipboard"), p => _module.SendClipboard(p));
        _files = Round("\uE724", L.T("nectar.send-files"), Choose);
        var buttons = new UniformGrid { Rows = 1, Margin = new Thickness(-3, 10, -3, 0) };
        foreach (var b in new ButtonBase[] { _find, _clipboard, _files }) { b.Margin = new Thickness(3, 0, 3, 0); buttons.Children.Add(b); }
        DockPanel.SetDock(buttons, Dock.Bottom);
        _live.Children.Add(buttons);
        _live.Children.Add(top);
        Children.Add(_live);
        Children.Add(_empty);
        Loaded += (_, _) => Raise(); // only now it is in its card
        UiKit.Watch(this, module.State, Refresh, nameof(NectarState.Phone), nameof(NectarState.Status), nameof(NectarState.Said));
    }

    Button Round(string glyph, string name, Action<NectarPhone> run)
    {
        var b = new Button { Style = (Style)Application.Current.FindResource("RoundButton"), Content = glyph, ToolTip = name };
        AutomationProperties.SetName(b, name);
        b.Click += (_, _) => { if (_module.State.Phone is { } p) run(p); };
        return b;
    }

    void Choose(NectarPhone p)
    {
        var dialog = new OpenFileDialog { Multiselect = true, Title = L.T("nectar.send-to", p.Name) };
        bool ok;
        using (_module.HoldOpen()) ok = dialog.ShowDialog() == true;
        if (ok) _module.Send(p, dialog.FileNames);
    }

    /// <summary>The card stands out of the notch's glass while the phone can be reached, sinks back while it cannot, and is flat without one. Each state is one new
    /// picture of the glass; in between nothing is drawn.</summary>
    void Raise()
    {
        DependencyObject? host = this;
        while (host is not null and not CardHost) host = VisualTreeHelper.GetParent(host);
        if (host is not CardHost card) return;
        var to = _module.State is { Status: NectarStatus.Ready, Phone: { } phone } ? phone.Online ? 1 : 0.35 : 0;
        if (!Motion.Enabled || !IsVisible) { card.BeginAnimation(GlassRelief.RaisedProperty, null); GlassRelief.SetRaised(card, to); return; }
        if (GlassRelief.GetRaised(card) == to) return;
        card.BeginAnimation(GlassRelief.RaisedProperty, new DoubleAnimation(to, TimeSpan.FromMilliseconds(320)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
    }

    void Refresh()
    {
        Raise();
        var s = _module.State;
        var phone = s.Status == NectarStatus.Ready ? s.Phone : null;
        _live.Visibility = phone is null ? Visibility.Collapsed : Visibility.Visible;
        _empty.Visibility = phone is null ? Visibility.Visible : Visibility.Collapsed;
        if (phone is null) { _empty.Content = Nothing(s.Status); return; }
        _name.Text = _name.ToolTip as string != phone.Name ? (string)(_name.ToolTip = phone.Name) : _name.Text;
        _line.Text = s.Said.Length > 0 ? s.Said : NectarText.Line(phone, DateTimeOffset.Now);
        _ring.Visibility = phone.Battery is null ? Visibility.Collapsed : Visibility.Visible;
        _noBattery.Visibility = phone.Battery is null ? Visibility.Visible : Visibility.Collapsed;
        if (phone.Battery is { } level) _ring.Show(new PeekGauge(level, phone.Charging, L.T("nectar.battery-of", phone.Name, level)), sweep: false);
        _ring.Opacity = phone.Online ? 1 : 0.5;
        _find.IsChecked = phone.Ringing;
        var find = phone.Ringing ? L.T("nectar.stop-ringing") : L.T("nectar.find");
        _find.ToolTip = find;
        AutomationProperties.SetName(_find, find);
        _find.IsEnabled = _clipboard.IsEnabled = _files.IsEnabled = phone.Online;
    }

    FrameworkElement Nothing(NectarStatus status)
    {
        if (status == NectarStatus.Looking) return UiKit.Text(L.T("nectar.looking"), "Muted");
        var (title, action, run) = status == NectarStatus.NoPhone
            ? (L.T("nectar.no-phone"), L.T("nectar.open"), (Action)_module.OpenNectar)
            : (L.T("nectar.closed"), L.T("nectar.how"), _module.OpenSettings);
        var button = new Button { Content = action, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 10, 0, 0) };
        button.Click += (_, _) => run();
        return new StackPanel { Children = { UiKit.Text(title), button } };
    }
}

/// <summary>What the card says about a phone in one line.</summary>
internal static class NectarText
{
    public static string Line(NectarPhone p, DateTimeOffset now)
    {
        if (p.Ringing) return L.T("nectar.rings");
        if (!p.Online) return p.LastSeen is { } at ? L.T("nectar.last-seen", Ago(now - at)) : L.T("nectar.offline");
        if (p.Charging) return p.FullInMinutes is { } left ? L.T("nectar.full-in", Span(left)) : L.T("nectar.charging");
        return p.Link switch
        {
            "lan" => L.T("nectar.link.wifi"),
            "usb" => L.T("nectar.link.usb"),
            "bluetooth" => L.T("nectar.link.bluetooth"),
            _ => L.T("nectar.online"),
        };
    }

    internal static string Span(int minutes) => minutes < 60 ? $"{minutes} min" : minutes % 60 == 0 ? $"{minutes / 60} h" : $"{minutes / 60} h {minutes % 60} min";
    static string Ago(TimeSpan t) => t.TotalMinutes < 1 ? L.T("nectar.moment") : t.TotalHours < 24 ? Span((int)t.TotalMinutes < 60 ? (int)t.TotalMinutes : (int)t.TotalHours * 60) : L.P("nectar.days", (long)t.TotalDays);
}

/// <summary>Settings, Phone: whether NectarLink answers, how to turn it on, and the battery warning.</summary>
internal static class NectarSection
{
    public static FrameworkElement Create(NectarModule module)
    {
        var page = UiKit.Page(L.T("nectar.phone"));
        var state = UiKit.Text("");
        var open = new Button { Content = L.T("nectar.open") };
        open.Click += (_, _) => module.OpenNectar();
        var status = UiKit.SettingsRow("NectarLink", "", new StackPanel { Orientation = Orientation.Horizontal, Children = { open } });
        page.Children.Add(UiKit.SettingsGroup([status], null, L.T("nectar.how.hint")));
        page.Children.Add(UiKit.SettingsGroup([UiKit.SettingsRow(L.T("nectar.low-battery"), L.T("nectar.low-battery.hint"),
            UiKit.Toggle(module.Settings.LowBattery, v => { module.Settings.LowBattery = v; module.Save(); }))], L.T("stats.battery")));
        return UiKit.Watch(page, module.State, () =>
        {
            var s = module.State;
            UiKit.SetRowHint(status, s.Status switch
            {
                NectarStatus.Ready => string.Join(", ", s.Phones.Select(p => p.Name)),
                NectarStatus.NoPhone => L.T("nectar.no-phone"),
                NectarStatus.Looking => L.T("nectar.looking"),
                _ => L.T("nectar.closed"),
            });
            open.Visibility = s.Status is NectarStatus.Ready or NectarStatus.NoPhone ? Visibility.Visible : Visibility.Collapsed;
        }, nameof(NectarState.Status), nameof(NectarState.Phones));
    }
}
