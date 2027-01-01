using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Bisel.Core;
using Bisel.Theme;

namespace Bisel.Modules.Volume;

/// <summary>The volume's own tab: the level large, a slider as wide as the card, and mute.</summary>
internal sealed class VolumeTab : Grid
{
    static readonly int[] Steps = [0, 25, 50, 75, 100];

    public VolumeTab(VolumeState s, Action<double> setLevel, Action<bool> setMute, Action openSettings)
    {
        Margin = PanelMetrics.Page;
        var number = UiKit.Bind(TabKit.Number(64), TextBlock.TextProperty, s, nameof(VolumeState.Text));
        number.HorizontalAlignment = HorizontalAlignment.Center;

        var slider = new Slider { Minimum = 0, Maximum = 100, SmallChange = 2, LargeChange = 10, IsMoveToPointEnabled = true, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 12, 0) };
        AutomationProperties.SetName(slider, L.T("volume.name"));
        slider.ValueChanged += (_, e) => setLevel(e.NewValue);
        var low = UiKit.Glyph(VolumeModule.SpeakerMuted, 18);
        var high = UiKit.Glyph(VolumeModule.Speaker, 18);
        DockPanel.SetDock(low, Dock.Left);
        DockPanel.SetDock(high, Dock.Right);
        foreach (var end in new[] { low, high }) end.VerticalAlignment = VerticalAlignment.Center;
        var bar = new DockPanel { Margin = new Thickness(0, 14, 0, 18), Children = { low, high, slider } };

        var steps = UiKit.Segments([.. Steps.Select(v => $"{v}%")], Array.IndexOf(Steps, (int)s.Level), i => setLevel(Steps[i]));
        steps.HorizontalAlignment = HorizontalAlignment.Center;

        // Transparent, so that the wheel works anywhere on the card.
        var body = new Grid { Background = Brushes.Transparent, Children = { new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { number, bar, steps } } } };
        var level = TabKit.Surface(body, 24);
        level.MouseWheel += (_, e) => { setLevel(s.Level + Math.Sign(e.Delta) * 2); e.Handled = true; };

        var mute = TabKit.Tile(VolumeModule.SpeakerMuted, L.T("volume.mute"), () => setMute(!s.Muted));
        var settings = TabKit.Tile("\uE8A7", L.T("volume.sound-settings"), openSettings);
        var live = TabKit.Beside((0, level), (218, TabKit.Stacked((0, mute), (0, settings))));
        var none = TabKit.Nothing(VolumeModule.Speaker, "", L.T("volume.no-playback-device"), L.T("volume.sound-settings"), openSettings);
        Children.Add(live);
        Children.Add(none);

        UiKit.Watch(this, s, () =>
        {
            live.Visibility = s.IsAvailable ? Visibility.Visible : Visibility.Collapsed;
            none.Visibility = s.IsAvailable ? Visibility.Collapsed : Visibility.Visible;
            slider.Value = s.Level;
            slider.Opacity = s.Muted ? 0.4 : 1;
            steps.Select(s.Muted ? -1 : Array.IndexOf(Steps, (int)s.Level));
            mute.Set(VolumeModule.SpeakerMuted, s.Muted ? L.T("volume.unmute") : L.T("volume.mute"), s.Muted);
        }, nameof(VolumeState.IsAvailable), nameof(VolumeState.Level), nameof(VolumeState.Muted));
    }
}
