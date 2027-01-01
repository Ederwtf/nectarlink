using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Bisel.Core;
using Bisel.Shell;
using Bisel.Theme;

namespace Bisel.Modules.Headphones;

/// <summary>The headphones' own tab: every paired one, with its battery as rings (left, right and case when they are told apart).</summary>
internal sealed class HeadphonesTab : Grid
{
    readonly HeadphonesState _st;
    readonly StackPanel _rows = new();
    readonly FrameworkElement _list;
    readonly ContentControl _empty = new() { IsTabStop = false, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
    readonly Action _openSettings;

    public HeadphonesTab(HeadphonesState st, Action openSettings)
    {
        (_st, _openSettings) = (st, openSettings);
        Margin = PanelMetrics.Page;
        var settings = new Button { Content = L.T("headphones.bluetooth-settings"), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 0) };
        settings.Click += (_, _) => openSettings();
        DockPanel.SetDock(settings, Dock.Bottom);
        _list = new DockPanel { Children = { settings, new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = _rows } } };
        Children.Add(_list);
        Children.Add(_empty);
        UiKit.Watch(this, st, Sync, nameof(HeadphonesState.Status), nameof(HeadphonesState.Rows));
    }

    void Sync()
    {
        var some = _st.Status == HeadphonesStatus.Rows;
        _list.Visibility = some ? Visibility.Visible : Visibility.Collapsed;
        _empty.Visibility = some ? Visibility.Collapsed : Visibility.Visible;
        _empty.Content = _st.Status switch
        {
            HeadphonesStatus.NonePaired => TabKit.Nothing(HeadphonesModule.Icon, "", L.T("headphones.none-paired"), L.T("headphones.bluetooth-settings"), _openSettings),
            HeadphonesStatus.BluetoothOff => TabKit.Nothing(HeadphonesModule.Icon, "", L.T("headphones.bluetooth-off"), L.T("headphones.bluetooth-settings"), _openSettings),
            _ => null,
        };
        _rows.Children.Clear();
        if (some) foreach (var r in _st.Rows) _rows.Children.Add(Row(r));
    }

    static FrameworkElement Row(HeadsetRow r)
    {
        FrameworkElement glyph = r.AirPods ? UiKit.LineIcon(Glyphs.Earbud, 22, "TextPrimaryBrush") : UiKit.Glyph(HeadphonesModule.Icon, 22, "TextPrimaryBrush");
        glyph.HorizontalAlignment = HorizontalAlignment.Center;
        glyph.VerticalAlignment = VerticalAlignment.Center;
        var disc = new Border { Width = 48, Height = 48, CornerRadius = new CornerRadius(24), VerticalAlignment = VerticalAlignment.Center, Child = glyph };
        disc.SetResourceReference(Border.BackgroundProperty, "ControlBrush");

        var rings = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var level in r.Levels)
        {
            var ring = new BatteryRing(44, 4, 13);
            ring.Show(new PeekGauge(level.Percent, level.Charging, level.Name), sweep: false);
            var one = new StackPanel { Margin = new Thickness(16, 0, 0, 0), Children = { ring } };
            if (level.Part.Length > 0)
            {
                var part = UiKit.Text(level.Part, "Muted");
                part.HorizontalAlignment = HorizontalAlignment.Center;
                part.Margin = new Thickness(0, 2, 0, 0);
                one.Children.Add(part);
            }
            rings.Children.Add(one);
        }

        var name = new TextBlock { Text = r.Name, ToolTip = r.Name, FontSize = 15, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 0, 0, 0), Children = { name, UiKit.Text(L.T(r.Connected ? "headphones.connected" : "headphones.not-connected")) } };
        DockPanel.SetDock(disc, Dock.Left);
        DockPanel.SetDock(rings, Dock.Right);
        var row = TabKit.Surface(new DockPanel { Children = { disc, rings, words } }, 14);
        row.MinHeight = 82;
        row.Margin = new Thickness(0, 0, 0, PanelMetrics.Gap);
        AutomationProperties.SetName(row, r.Name);
        return row;
    }
}
