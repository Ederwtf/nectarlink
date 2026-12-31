using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Bisel.Core;
using Bisel.Theme;
using Bisel.Theme.Liquid;

namespace Bisel.Shell.Settings;

/// <summary>What the notch is made of, its form, what its pill shows, and the color of what is selected.</summary>
internal static class AppearanceSection
{
    static readonly (string Hex, string Name)[] Accents = [("#0A84FF", "blue"), ("#BF5AF2", "purple"), ("#FF375F", "pink"), ("#FF453A", "red"), ("#FF9F0A", "orange"),
        ("#FFD60A", "yellow"), ("#30D158", "green"), ("#40C8E0", "teal")];

    public static FrameworkElement Create(GeneralSettings gs, CardLayout layout, ShellController shell)
    {
        var page = UiKit.Page(L.T("settings.appearance.title"));

        // ---------- material ----------
        var material = UiKit.Segments([L.T("settings.appearance.material.melt"), L.T("settings.appearance.material.black"), L.T("settings.appearance.material.glass")], (int)gs.Material, i => gs.Material = (NotchMaterial)i);
        AutomationProperties.SetAutomationId(material, "material");
        var materialRow = UiKit.SettingsRow(L.T("settings.appearance.material"), "", material);
        var tint = UiKit.SliderBox(0, 100, 5, gs.GlassTint, v => gs.GlassTint = v, "", L.T("settings.appearance.tint.clear"), L.T("settings.appearance.tint.dark"));
        var tintRow = UiKit.SettingsRow(L.T("settings.appearance.tint"), L.T("settings.appearance.tint.hint"), tint);
        var adaptRow = UiKit.SettingsRow(L.T("settings.appearance.adaptive"), L.T("settings.appearance.adaptive.hint"), GeneralSection.Bound(gs, nameof(GeneralSettings.AdaptiveGlass), "adaptive-glass"));
        var ecoRow = UiKit.SettingsRow(L.T("settings.appearance.eco"), L.T("settings.appearance.eco.hint"), GeneralSection.Bound(gs, nameof(GeneralSettings.EcoGlass), "eco-glass"));
        var open = new Button { Content = L.T("settings.appearance.fine.open") };
        AutomationProperties.SetAutomationId(open, "glass-config");
        open.Click += (_, _) => Edit(shell.Glass?.ConfigPath);
        var fineRow = UiKit.SettingsRow(L.T("settings.appearance.fine"), "", open);
        void Fine() => UiKit.SetRowHint(fineRow, shell.Glass?.Problem ?? L.T("settings.appearance.fine.hint"));
        Fine();
        fineRow.Loaded += (_, _) => { shell.GlassTuned += Fine; Fine(); };
        fineRow.Unloaded += (_, _) => shell.GlassTuned -= Fine;
        void Material()
        {
            UiKit.SetRowHint(materialRow, gs.Material switch
            {
                NotchMaterial.Black => L.T("settings.appearance.material.black.hint"),
                NotchMaterial.Glass => L.T("settings.appearance.material.glass.hint"),
                _ => L.T("settings.appearance.material.melt.hint"),
            } + (gs.Material == NotchMaterial.Black ? "" : Unavailable()));
            foreach (var row in new[] { tintRow, adaptRow, ecoRow, fineRow })
            {
                row.IsEnabled = gs.Material != NotchMaterial.Black;
                row.Opacity = row.IsEnabled ? 1 : 0.45;
            }
        }
        UiKit.Watch(materialRow, gs, Material, nameof(GeneralSettings.Material));
        UiKit.Watch(materialRow, LiquidStatus.Current, Material, nameof(LiquidStatus.State));
        page.Children.Add(UiKit.SettingsGroup([materialRow, tintRow, adaptRow, ecoRow, fineRow], L.T("settings.appearance.surface")));

        // ---------- form ----------
        var form = UiKit.Segments([L.T("settings.appearance.form.notch"), L.T("settings.appearance.form.island")], (int)gs.Form, i => gs.Form = (NotchForm)i);
        AutomationProperties.SetAutomationId(form, "form");
        var pill = UiKit.Segments([L.T("settings.appearance.pill.minimal"), L.T("settings.appearance.pill.detailed")], (int)gs.PillStyle, i => gs.PillStyle = (PillStyle)i);
        AutomationProperties.SetAutomationId(pill, "pill-style");
        page.Children.Add(UiKit.SettingsGroup([
            UiKit.SettingsRow(L.T("settings.appearance.form"), L.T("settings.appearance.form.hint"), form),
            UiKit.SettingsRow(L.T("settings.appearance.pill"), L.T("settings.appearance.pill.hint"), pill),
            UiKit.SettingsRow(L.T("settings.appearance.sound-bars"), L.T("settings.appearance.sound-bars.hint"), GeneralSection.Bound(gs, nameof(GeneralSettings.SoundBars), "sound-bars")),
        ], L.T("settings.appearance.shape")));

        // ---------- color ----------
        var theme = UiKit.Segments([L.T("settings.appearance.system"), L.T("settings.appearance.light"), L.T("settings.appearance.dark")],
            gs.Theme switch { ThemeChoice.Light => 1, ThemeChoice.Dark => 2, _ => 0 }, i => gs.Theme = i switch { 1 => ThemeChoice.Light, 2 => ThemeChoice.Dark, _ => ThemeChoice.System });
        AutomationProperties.SetAutomationId(theme, "theme");
        page.Children.Add(UiKit.SettingsGroup([
            UiKit.SettingsRow(L.T("settings.appearance.theme"), L.T("settings.appearance.theme.hint"), theme),
            UiKit.SettingsRow(L.T("settings.appearance.accent-color"), null, Swatches(gs)),
            UiKit.SettingsRow(L.T("settings.appearance.reduce-motion"), L.T("settings.appearance.reduce-motion.hint"), GeneralSection.Bound(gs, nameof(GeneralSettings.ReduceMotion), "reduce-motion")),
        ], L.T("settings.appearance.color")));

        // ---------- Home ----------
        page.Children.Add(UiKit.SettingsGroup(layout.Ordered.Select(c => (FrameworkElement)UiKit.SettingsRow(c.Title, null, UiKit.Toggle(layout.IsVisible(c.Id), v => layout.SetVisible(c.Id, v)))),
            L.T("settings.appearance.home-cards"), L.T("settings.appearance.hidden-cards-keep-their-slot-and")));
        return page;
    }

    /// <summary>Opens a text file with the program the user chose for it, or with Notepad.</summary>
    static void Edit(string? path)
    {
        if (path is null || !File.Exists(path)) return;
        try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose(); }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException) { Process.Start(new ProcessStartInfo("notepad.exe") { ArgumentList = { path }, UseShellExecute = false })?.Dispose(); }
    }

    /// <summary>Why there is no glass here, in words, or nothing.</summary>
    static string Unavailable() => LiquidStatus.Current.State switch
    {
        "transparency" => " " + L.T("settings.appearance.glass.transparency-off"),
        "contrast" => " " + L.T("settings.appearance.glass.high-contrast"),
        "os" => " " + L.T("settings.appearance.glass.os"),
        "covered" => " " + L.T("settings.appearance.glass.covered"),
        "diagnostic" => "",
        "off" or "ready" or "on" or "starting" or "" => "",
        _ => " " + L.T("settings.appearance.glass.failed"),
    };

    /// <summary>Eight colors and Windows' own, as macOS shows them: small dots, the chosen one with a white middle.</summary>
    static StackPanel Swatches(GeneralSettings gs)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        var windows = SystemParameters.WindowGlassColor;
        foreach (var (hex, name) in Accents.Append((Hex: "", Name: "windows")))
        {
            Brush fill = hex.Length > 0 ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex))
                : new LinearGradientBrush([new(Color.FromRgb(windows.R, windows.G, windows.B), 0.5), new(Color.FromRgb(0x8E, 0x8E, 0x93), 0.5)], 45);
            var middle = new Border { Width = 6, Height = 6, CornerRadius = new CornerRadius(3), Background = Brushes.White };
            var dot = new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(9), Background = fill, Child = middle, HorizontalAlignment = HorizontalAlignment.Center };
            var button = new RadioButton { Style = (Style)Application.Current.FindResource("SwatchButton"), Content = dot, GroupName = "accent", ToolTip = L.T("settings.appearance.accent." + name),
                IsChecked = string.Equals(hex, gs.AccentColor, StringComparison.OrdinalIgnoreCase) };
            AutomationProperties.SetName(button, L.T("settings.appearance.accent." + name));
            void Mark() => middle.Visibility = button.IsChecked == true ? Visibility.Visible : Visibility.Hidden;
            Mark();
            button.Checked += (_, _) => { gs.AccentColor = hex; Mark(); };
            button.Unchecked += (_, _) => Mark();
            row.Children.Add(button);
        }
        return row;
    }
}
