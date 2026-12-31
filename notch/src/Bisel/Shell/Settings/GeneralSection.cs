using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using Bisel.Core;
using Bisel.Theme;
using Bisel.Theme.Liquid;

namespace Bisel.Shell.Settings;

/// <summary>Where the notch is, how it opens, and how it lives with Windows.</summary>
public static class GeneralSection
{
    public static FrameworkElement Create(GeneralSettings gs, Action restart, Action resetSpots, Action<NotchPositionMode> setNotchPosition)
    {
        var page = UiKit.Page(L.T("settings.general.title"));
        page.Children.Add(Place(gs, resetSpots, setNotchPosition));
        page.Children.Add(Opening(gs));
        page.Children.Add(System(gs, restart));
        return page;
    }

    static StackPanel Place(GeneralSettings gs, Action resetSpots, Action<NotchPositionMode> setNotchPosition)
    {
        // One display, or the pill on every display.
        var monitors = Monitors.List();
        var display = Named(new ComboBox { MinWidth = 180, MaxWidth = 260 }, "display");
        for (var i = 0; i < monitors.Count; i++) display.Items.Add(monitors[i].Label(i));
        if (monitors.Count > 1 || gs.AllDisplays) display.Items.Add(L.T("settings.general.all-displays"));
        display.SelectedIndex = gs.AllDisplays ? display.Items.Count - 1 : Math.Clamp(gs.MonitorIndex, 0, Math.Max(0, monitors.Count - 1));
        var displayRow = UiKit.SettingsRow(L.T("settings.general.monitor"), "", display);

        // One spot for every app, or a spot per app; Reset centers it (and forgets the app spots).
        var position = Named(new ComboBox { MinWidth = 120, Items = { L.T("settings.general.same-for-every-app"), L.T("settings.general.each-app-has-its-own") },
            SelectedIndex = gs.NotchPosition == NotchPositionMode.PerApp ? 1 : 0 }, "notch-position");
        var reset = new Button { Content = L.T("settings.general.reset"), Margin = new Thickness(8, 0, 0, 0) };
        reset.Click += (_, _) => resetSpots();
        var positionRow = UiKit.SettingsRow(L.T("settings.general.notch-position"), "", new StackPanel { Orientation = Orientation.Horizontal, Children = { position, reset } });

        var thin = Bound(gs, nameof(GeneralSettings.ThinLine), "thin-line");
        // The pill slides off or tucks away from the tabs of the window in front. The thin line leaves it nothing to do.
        var room = Bound(gs, nameof(GeneralSettings.MakeRoomForTabs), "make-room-for-tabs");
        var roomRow = UiKit.SettingsRow(L.T("settings.general.make-room-for-tabs"), L.T("settings.general.make-room-for-tabs.hint"), room);

        void Hints()
        {
            UiKit.SetRowHint(displayRow, gs.AllDisplays ? L.T("settings.general.all-displays.hint") : L.T("settings.general.monitor.hint"));
            UiKit.SetRowHint(positionRow, (gs.AllDisplays, position.SelectedIndex == 1) switch
            {
                (false, true) => L.T("settings.general.drag-the-pill-sideways-to-move"),
                (false, false) => L.T("settings.general.drag-the-pill-sideways-to-move-it"),
                (true, true) => L.T("settings.general.all-displays.each-app-has-its-own"),
                (true, false) => L.T("settings.general.all-displays.same-for-every-app"),
            });
            room.IsEnabled = !gs.ThinLine;
            roomRow.Opacity = gs.ThinLine ? 0.45 : 1;
        }
        Hints();
        UiKit.Watch(roomRow, gs, Hints, nameof(GeneralSettings.ThinLine));
        display.SelectionChanged += (_, _) =>
        {
            if (display.SelectedIndex < 0) return;
            var one = display.SelectedIndex < monitors.Count;
            if (one) gs.MonitorIndex = display.SelectedIndex;
            gs.AllDisplays = !one;
            Hints();
        };
        position.SelectionChanged += (_, _) =>
        {
            setNotchPosition(position.SelectedIndex == 1 ? NotchPositionMode.PerApp : NotchPositionMode.Everywhere);
            Hints();
        };
        return UiKit.SettingsGroup([displayRow, positionRow,
            UiKit.SettingsRow(L.T("settings.general.thin-line"), L.T("settings.general.thin-line.hint"), thin), roomRow], L.T("settings.general.place"));
    }

    static StackPanel Opening(GeneralSettings gs)
    {
        var openOn = UiKit.Segments([L.T("settings.general.hover"), L.T("settings.general.click")], gs.OpenOn == PanelOpenTrigger.Click ? 1 : 0,
            i => gs.OpenOn = i == 1 ? PanelOpenTrigger.Click : PanelOpenTrigger.Hover);
        AutomationProperties.SetAutomationId(openOn, "open-on");
        var hoverDelay = UiKit.SettingsRow(L.T("settings.general.hover-delay"), "", UiKit.SliderBox(0, 600, 10, gs.HoverDwellMs, v => gs.HoverDwellMs = v, "ms"));
        var closeDelay = UiKit.SettingsRow(L.T("settings.general.close-delay"), L.T("settings.general.close-delay.hint"),
            UiKit.SliderBox(100, 1500, 50, gs.LeaveDelayMs, v => gs.LeaveDelayMs = v, "ms"));
        // With a click only a dragged file still waits for the hover delay, and a click outside closes the panel.
        UiKit.Watch(openOn, gs, () =>
        {
            var click = gs.OpenOn == PanelOpenTrigger.Click;
            UiKit.SetRowHint(hoverDelay, click ? L.T("settings.general.how-long-files-dragged-onto-the") : L.T("settings.general.how-long-the-pointer-must-rest"));
            closeDelay.IsEnabled = !click;
            closeDelay.Opacity = click ? 0.45 : 1;
        }, nameof(GeneralSettings.OpenOn));
        return UiKit.SettingsGroup([UiKit.SettingsRow(L.T("settings.general.open-on"), L.T("settings.general.open-on.hint"), openOn), hoverDelay, closeDelay,
            UiKit.SettingsRow(L.T("settings.general.keep-panel-open"), L.T("settings.general.keep-panel-open.hint"), Bound(gs, nameof(GeneralSettings.Pinned), "pinned"))],
            L.T("settings.general.opening"));
    }

    static StackPanel System(GeneralSettings gs, Action restart)
    {
        var capture = Bound(gs, nameof(GeneralSettings.HideFromCapture), "hide-from-capture");
        var captureRow = UiKit.SettingsRow(L.T("settings.general.hide-from-screen-sharing"), L.T("settings.general.hide-from-screen-sharing.hint"), capture);
        // Glass that never goes away leaves the notch out of captures whatever this says, so the switch keeps its value and says so.
        UiKit.Watch(captureRow, gs, () =>
        {
            var forced = gs.Material == NotchMaterial.Glass && ScreenCapture.OsSupported;
            capture.IsEnabled = !forced;
            UiKit.SetRowHint(captureRow, forced ? L.T("settings.general.hide-from-screen-sharing.glass") : L.T("settings.general.hide-from-screen-sharing.hint"));
        }, nameof(GeneralSettings.Material));
        return UiKit.SettingsGroup([Language(gs, restart),
            UiKit.SettingsRow(L.T("settings.general.start-with-windows"), L.T("settings.general.start-with-windows.hint"), Bound(gs, nameof(GeneralSettings.StartWithWindows), "start-with-windows")),
            captureRow], L.T("settings.general.system"));
    }

    /// <summary>System default, then each catalog language by its own name. Applies on restart.</summary>
    static FrameworkElement Language(GeneralSettings gs, Action restart)
    {
        var language = Named(new ComboBox { MinWidth = 160 }, "language");
        language.Items.Add(L.T("settings.general.language.system-default"));
        foreach (var l in L.Languages) language.Items.Add(l.Name);
        language.SelectedIndex = L.Languages.ToList().FindIndex(l => l.Code == gs.Language) + 1; // an unknown code shows as System default
        var apply = Named(new Button { Content = L.T("settings.general.language.restart"), Style = (Style)Application.Current.FindResource("LinkButton"), Margin = new Thickness(0, 0, 12, 0),
            VerticalAlignment = VerticalAlignment.Center }, "language-restart");
        apply.Click += (_, _) => restart();
        // The link shows while the saved choice differs from the one this run started with.
        void Pending() => apply.Visibility = (language.SelectedIndex == 0 ? "" : gs.Language) == L.StartChoice ? Visibility.Collapsed : Visibility.Visible;
        Pending();
        language.SelectionChanged += (_, _) =>
        {
            if (language.SelectedIndex < 0) return;
            gs.Language = language.SelectedIndex == 0 ? "" : L.Languages[language.SelectedIndex - 1].Code;
            Pending();
        };
        return UiKit.SettingsRow(L.T("settings.general.language"), L.T("settings.general.language.hint"), new StackPanel { Orientation = Orientation.Horizontal, Children = { apply, language } });
    }

    static T Named<T>(T control, string id) where T : DependencyObject { AutomationProperties.SetAutomationId(control, id); return control; }

    /// <summary>Two-way bound, so a change made elsewhere (the pin button in the panel header) shows up on an open page.</summary>
    internal static CheckBox Bound(INotifyPropertyChanged source, string property, string id)
    {
        var t = Named(UiKit.Toggle(), id);
        t.SetBinding(global::System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty, new Binding(property) { Source = source, Mode = BindingMode.TwoWay });
        return t;
    }
}
