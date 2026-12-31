using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Bisel.Core;
using Bisel.Theme;

namespace Bisel.Shell.Settings;

internal static class AboutSection
{
    public static FrameworkElement Create(Action quit)
    {
        var page = UiKit.Page(L.T("settings.about.title"));
        var identity = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 24) };
        identity.Children.Add(new Image { Source = AppIcon.Render(192), Width = 96, Height = 96, Margin = new Thickness(0, 0, 0, 12) });
        identity.Children.Add(new TextBlock { Text = "Bisel", Style = (Style)Application.Current.FindResource("Title1"), HorizontalAlignment = HorizontalAlignment.Center });
        var version = UiKit.Text(L.T("settings.about.version", Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? ""), "Caption");
        version.HorizontalAlignment = HorizontalAlignment.Center;
        version.Margin = new Thickness(0, 4, 0, 0);
        identity.Children.Add(version);
        page.Children.Add(identity);

        page.Children.Add(UiKit.SettingsGroup([
            UiKit.SettingsRow(L.T("settings.about.hover-the-notch"), L.T("settings.about.hover-the-notch.hint"), new TextBlock()),
            UiKit.SettingsRow(L.T("settings.about.click-the-notch"), L.T("settings.about.click-the-notch.hint"), new TextBlock()),
            UiKit.SettingsRow(L.T("settings.about.escape-or-click-outside"), L.T("settings.about.escape-or-click-outside.hint"), new TextBlock()),
        ], L.T("settings.about.using-bisel")));

        page.Children.Add(UiKit.SettingsGroup([
            UiKit.SettingsRow("QNotch", L.T("settings.about.qnotch"), new TextBlock()),
            UiKit.SettingsRow("V-Notch", L.T("settings.about.v-notch"), new TextBlock()),
            UiKit.SettingsRow(L.T("settings.about.others"), L.T("settings.about.others.hint"), new TextBlock()),
        ], L.T("settings.about.built-on"), L.T("settings.about.licenses")));

        var exit = new Button { Content = L.T("settings.about.quit-bisel") };
        AutomationProperties.SetAutomationId(exit, "quit-bisel");
        exit.Click += (_, _) => quit();
        page.Children.Add(UiKit.SettingsGroup([UiKit.SettingsRow(L.T("settings.about.quit-bisel"), L.T("settings.about.quit-bisel.hint"), exit)]));
        return page;
    }
}
