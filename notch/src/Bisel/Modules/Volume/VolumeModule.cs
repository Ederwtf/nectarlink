using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using Bisel.Core;
using Bisel.Shell;
using Bisel.Theme;

namespace Bisel.Modules.Volume;

internal sealed partial class VolumeState : ObservableObject
{
    /// <summary>False without a playback device (render "unavailable").</summary>
    [ObservableProperty] bool _isAvailable = true;
    /// <summary>0..100.</summary>
    [ObservableProperty, NotifyPropertyChangedFor(nameof(Text))] double _level;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(Text))] bool _muted;

    public string Text => Muted ? L.T("volume.muted") : $"{Level:0}%";
}

/// <summary>volume.json</summary>
public sealed class VolumeSettings
{
    /// <summary>A volume key shows the level in the pill for a moment.</summary>
    public bool ShowInPill { get; set; } = true;
}

/// <summary>
/// System volume: a tab and a card with a slider, mute and the mouse wheel, and a bar in the pill while the volume keys are in use. Event driven: the device reports
/// changes made elsewhere, and the default device is read again each time the panel opens (it may have changed). No timer.
/// </summary>
public sealed class VolumeModule : INotchModule, ICadenceAware
{
    internal const string Speaker = "", SpeakerMuted = "";

    readonly VolumeState _st = new();
    readonly VolumeCom _com = new();
    ModuleContext _ctx = null!;
    VolumeSettings _set = new();
    IDisposable? _peek;

    public void Initialize(ModuleContext ctx)
    {
        _ctx = ctx;
        _set = ctx.Settings.Get<VolumeSettings>("volume");
        ctx.Cards.Register(new CardDescriptor("volume", L.T("volume.name"), 25, Card, DefaultVisible: false));
        ctx.Tabs.Register(new TabDescriptor("volume", L.T("volume.name"), Speaker, 60, () => new VolumeTab(_st, SetLevel, SetMute, OpenSoundSettings)));
        ctx.SettingsSections.Register(new SettingsSectionDescriptor("volume", L.T("volume.name"), Speaker, 53, Section));
        if (ctx.Settings.ReadOnly) // snapshot run: demo level, never touch the audio device
        {
            _st.Level = 62;
            ctx.Demos.Register(new DemoState("volume.peek", "volume-peek", 61, () => { var peek = ctx.Shell.Peek(Bar(62, false)); return () => peek?.Dispose(); }, View: "peek-volume"));
            return;
        }
        _com.Changed += (level, muted) => ctx.Bus.Run(() => Apply(level, muted, told: true));
        Open(); // it reports its changes from now on
    }

    static PeekContent Bar(double level, bool muted) => new(muted || level == 0 ? SpeakerMuted : Speaker, muted ? L.T("volume.muted") : $"{level:0}%", "TextPrimaryBrush", Bar: muted ? 0 : level / 100);

    FrameworkElement Section()
    {
        var page = UiKit.Page(L.T("volume.name"));
        page.Children.Add(UiKit.SettingsGroup([UiKit.SettingsRow(L.T("volume.show-in-notch"), L.T("volume.show-in-notch.hint"),
            UiKit.Toggle(_set.ShowInPill, v => { _set.ShowInPill = v; _ctx.Settings.Save("volume", _set); }))]));
        return page;
    }

    public void SetCadence(Cadence cadence)
    {
        if (cadence != Cadence.Fast || _ctx.Settings.ReadOnly) return;
        Open();
    }

    /// <summary>Reads the default device, which may have changed, and listens to it. What it reads is a starting point, not a change.</summary>
    void Open()
    {
        Task.Run(() =>
        {
            var v = _com.Open();
            _ctx.Bus.Run(() =>
            {
                _st.IsAvailable = v is not null;
                if (v is { } x) Apply(x.Level, x.Muted, told: false);
            });
        });
    }

    /// <param name="told">The device told about a change made elsewhere (a volume key), so the pill shows it.</param>
    void Apply(float level, bool muted, bool told)
    {
        var now = Math.Round(level * 100);
        var changed = now != _st.Level || muted != _st.Muted;
        (_st.Level, _st.Muted) = (now, muted);
        if (!told || !changed || !_set.ShowInPill) return;
        // The new one first: the bar goes on from where it is instead of starting over.
        var last = _peek;
        _peek = _ctx.Shell.Peek(Bar(now, muted), 1600);
        last?.Dispose();
    }

    void SetLevel(double level)
    {
        level = Math.Clamp(Math.Round(level), 0, 100);
        if (level == _st.Level) return;
        // one per drag, wheel spin or key run, not per step
        _st.Level = level;
        _com.SetLevel((float)(level / 100));
        if (_st.Muted && level > 0) SetMute(false);
    }

    void SetMute(bool mute)
    {
        _st.Muted = mute;
        _com.SetMute(mute);
    }

    void OpenSoundSettings()
    {
        if (_ctx.Settings.ReadOnly) return;
        try { Process.Start(new ProcessStartInfo("ms-settings:sound") { UseShellExecute = true })?.Dispose(); _ctx.Shell.ClosePanel(); }
        catch (Exception ex) { Log.Warn("Could not open the sound settings", ex); }
    }

    FrameworkElement Card()
    {
        var mute = new Button { Style = (Style)Application.Current.FindResource("IconButton"), ToolTip = L.T("volume.mute-or-unmute.tip") };
        mute.Margin = new Thickness(-7, 0, 4, 0);
        mute.Click += (_, _) => { SetMute(!_st.Muted); };
        var text = new TextBlock { FontSize = 22, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
        UiKit.Bind(text, TextBlock.TextProperty, _st, nameof(VolumeState.Text));
        var top = new StackPanel { Orientation = Orientation.Horizontal };
        top.Children.Add(mute);
        top.Children.Add(text);

        var slider = new Slider { Minimum = 0, Maximum = 100, SmallChange = 2, LargeChange = 10, IsMoveToPointEnabled = true, Margin = new Thickness(0, 12, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(slider, L.T("volume.name"));
        slider.ValueChanged += (_, e) => SetLevel(e.NewValue);

        var live = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        live.Children.Add(top);
        live.Children.Add(slider);
        var none = Placeholder.Create(Speaker, "", L.T("volume.no-playback-device"));

        // Transparent background so the wheel works anywhere on the card body.
        var root = new Grid { Background = System.Windows.Media.Brushes.Transparent };
        root.Children.Add(live);
        root.Children.Add(none);
        root.MouseWheel += (_, e) =>
        {
            if (_st.IsAvailable) SetLevel(_st.Level + Math.Sign(e.Delta) * 2);
            e.Handled = true;
        };

        void Refresh()
        {
            live.Visibility = _st.IsAvailable ? Visibility.Visible : Visibility.Collapsed;
            none.Visibility = _st.IsAvailable ? Visibility.Collapsed : Visibility.Visible;
            mute.Content = _st.Muted || _st.Level == 0 ? SpeakerMuted : Speaker;
            slider.Value = _st.Level;
            slider.Opacity = _st.Muted ? 0.4 : 1;
        }
        _st.PropertyChanged += (_, _) => Refresh();
        Refresh();
        return root;
    }
}
