using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Bisel.Core;
using Bisel.Modules;
using Bisel.Theme;

namespace Bisel.Shell;

/// <summary>
/// The minimal pill: what is going on, at its two ends, with quiet black between them. Something at the leading end says what it is (a cover, a glyph), something
/// at the trailing end how it goes (bars, time left, a count). With nothing going on there is only the time. A new song shows its title for a moment.
/// </summary>
internal sealed class ActivityPill : Grid, IDisposable
{
    const double Quiet = 88;
    static readonly TimeSpan TitleFor = TimeSpan.FromSeconds(3.5);

    readonly PillStates _states;
    readonly Border _cover = new() { Width = 22, Height = 22, CornerRadius = new CornerRadius(6) };
    readonly TextBlock _glyph = UiKit.Glyph("", 15), _coverGlyph = UiKit.Glyph(Glyphs.Music, 11), _pause = UiKit.Glyph(Glyphs.Pause, 11);
    readonly TextBlock _text = new() { FontSize = 13, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, MaxWidth = 150, TextTrimming = TextTrimming.CharacterEllipsis };
    readonly TextBlock _middle = new() { FontSize = 13, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = 240, TextTrimming = TextTrimming.CharacterEllipsis };
    readonly SoundBars _bars = new();
    readonly Grid _lead = new() { VerticalAlignment = VerticalAlignment.Center }, _trail = new() { VerticalAlignment = VerticalAlignment.Center };
    readonly IDisposable _playback;
    readonly DispatcherTimer _titleTimer;
    ImageSource? _art;
    string _shown = "";
    bool _title;

    /// <summary>Its width may be another one now.</summary>
    public event Action? Resized;

    public ActivityPill(PillStates states)
    {
        _states = states;
        Margin = new Thickness(8, 0, 12, 0);
        VerticalAlignment = VerticalAlignment.Center;
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        ColumnDefinitions.Add(new ColumnDefinition());
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _coverGlyph.HorizontalAlignment = HorizontalAlignment.Center;
        _coverGlyph.VerticalAlignment = _glyph.VerticalAlignment = _pause.VerticalAlignment = VerticalAlignment.Center;
        _glyph.Margin = new Thickness(5, 0, 0, 0);
        foreach (var e in new UIElement[] { _cover, _glyph }) _lead.Children.Add(e);
        foreach (var e in new UIElement[] { _bars, _pause, _text }) _trail.Children.Add(e);
        SetColumn(_middle, 1);
        SetColumn(_trail, 2);
        Children.Add(_lead);
        Children.Add(_middle);
        Children.Add(_trail);
        _titleTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TitleFor };
        _titleTimer.Tick += (_, _) => { _titleTimer.Stop(); _title = false; Show(); };
        _states.Changed += Show;
        _states.Began += OnBegan;
        _playback = _states.Watch<PillPlayback>(PillStates.Playing, p => { if (!ReferenceEquals(_art, p.Cover)) { _art = p.Cover; ShowCover(); } });
        SizeChanged += (_, _) => Resized?.Invoke();
        ShowCover();
        Show();
    }

    void OnBegan(bool state, bool song)
    {
        if (!song || _states.State != PillStates.Playing || _states.Text.Length == 0) return;
        _title = true;
        _titleTimer.Stop();
        _titleTimer.Start();
        Show();
    }

    void ShowCover()
    {
        if (_art is { } art)
        {
            _cover.Background = new ImageBrush(art) { Stretch = Stretch.UniformToFill };
            _cover.Child = null;
        }
        else
        {
            _cover.SetResourceReference(Border.BackgroundProperty, "ControlHoverBrush");
            _cover.Child = _coverGlyph;
        }
        _bars.Color = CoverTint.Of(_art);
    }

    static void Set(UIElement e, bool on) => e.Visibility = on ? Visibility.Visible : Visibility.Collapsed;

    void Show()
    {
        var state = _states.State;
        bool rest = state == PillStates.Rest, playing = state == PillStates.Playing, paused = state == PillStates.Paused, media = playing || paused;
        if (!playing) _title = false;
        Set(_cover, media);
        _cover.Opacity = paused ? 0.6 : 1;
        Set(_bars, playing);
        _bars.Playing = playing;
        Set(_pause, paused);
        Set(_glyph, !rest && !media);
        Set(_text, !rest && !media);
        _glyph.Text = _states.Glyph;
        var color = state switch { "agent-waiting" or "timer" or "timer-ended" => "WarningBrush", "battery-low" => "DangerBrush", "phone-ringing" => "AccentTextBrush", _ => "TextPrimaryBrush" };
        _glyph.SetResourceReference(TextBlock.ForegroundProperty, color);
        _text.SetResourceReference(TextBlock.ForegroundProperty, color);
        _text.Text = _states.Text;
        _middle.Text = rest ? _states.Clock.Length > 0 ? _states.Clock : _states.Text : _title ? _states.Text : "";
        _middle.MinWidth = rest ? 0 : Quiet;
        _middle.Margin = new Thickness(rest ? 4 : 12, 0, rest ? 0 : 12, 0);
        AutomationProperties.SetName(this, rest ? _states.Clock : _states.Text);
        var key = state + (_title ? "+" : "");
        if (key == _shown) return;
        _shown = key;
        // What arrives comes out of a small blur of size and light; the pill's own spring does the rest.
        if (Motion.Enabled && !Motion.Instant)
            foreach (var e in new UIElement[] { _lead, _middle, _trail })
                e.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260)) { FillBehavior = FillBehavior.Stop, EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
    }

    public void Dispose()
    {
        _titleTimer.Stop();
        _states.Changed -= Show;
        _states.Began -= OnBegan;
        _playback.Dispose();
    }
}

/// <summary>The second activity in its droplet: one glyph, or the cover of what plays.</summary>
internal sealed class ActivityDroplet : Grid
{
    readonly TextBlock _glyph = UiKit.Glyph("", 14);
    readonly Border _cover = new() { Width = 20, Height = 20, CornerRadius = new CornerRadius(10) };

    public ActivityDroplet()
    {
        _glyph.HorizontalAlignment = _cover.HorizontalAlignment = HorizontalAlignment.Center;
        _glyph.VerticalAlignment = _cover.VerticalAlignment = VerticalAlignment.Center;
        Children.Add(_glyph);
        Children.Add(_cover);
    }

    public void Show(PillState state)
    {
        var cover = (state as PillValue<PillPlayback>)?.Value.Cover;
        _cover.Background = cover is null ? null : new ImageBrush(cover) { Stretch = Stretch.UniformToFill };
        _cover.Visibility = cover is null ? Visibility.Collapsed : Visibility.Visible;
        _glyph.Visibility = cover is null ? Visibility.Visible : Visibility.Collapsed;
        _glyph.Text = state.Glyph;
        _glyph.SetResourceReference(TextBlock.ForegroundProperty, state.Id is "timer" or "agent-waiting" or "timer-ended" ? "WarningBrush" : "TextPrimaryBrush");
        AutomationProperties.SetName(this, state.Text);
    }
}
