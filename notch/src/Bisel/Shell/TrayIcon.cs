using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using Bisel.Core;
using Bisel.Interop;
using Bisel.Shell.GameMode;

namespace Bisel.Shell;

/// <summary>Notification-area icon via Shell_NotifyIcon. Messages arrive on the notch window (no extra window or thread).</summary>
public sealed unsafe class TrayIcon : IDisposable
{
    const int CallbackMessage = Native.WM_APP + 1;
    readonly NotchWindow _w;
    readonly ShellController _shell;
    readonly Shortcuts _shortcuts;
    readonly Action _exit;
    readonly uint _taskbarCreated = Native.RegisterWindowMessage("TaskbarCreated");
    DispatcherTimer? _later;
    bool _gone;
    nint _icon, _iconActive; // active (amber): Game mode is forced or the game bar is showing

    internal TrayIcon(NotchWindow window, ShellController shell, Shortcuts shortcuts, Action exit)
    {
        _w = window; _shell = shell; _shortcuts = shortcuts; _exit = exit;
        var size = Math.Max(16, Native.GetSystemMetrics(Native.SM_CXSMICON));
        _icon = AppIcon.CreateHIcon(size);
        _iconActive = AppIcon.CreateHIcon(size, System.Windows.Media.Color.FromRgb(0xF5, 0xA5, 0x24));
        _w.Source.AddHook(Hook);
        Add();
        shell.ModeChanged += _ => UpdateTip();
        shell.GameMode.OverrideChanged += _ => UpdateTip();
    }

    NOTIFYICONDATAW Data(uint flags)
    {
        var d = new NOTIFYICONDATAW
        {
            cbSize = (uint)sizeof(NOTIFYICONDATAW), hWnd = _w.Hwnd, uID = 1, uFlags = flags,
            uCallbackMessage = CallbackMessage, hIcon = _shell.Mode == ShellMode.GameBar || _shell.GameMode.Override != GameModeOverride.Auto ? _iconActive : _icon,
        };
        var tip = "Bisel\n" + (_shell.Mode == ShellMode.GameBar
            ? L.T("tray.game-mode-game-bar-showing", Label(_shell.GameMode.Override))
            : L.T("tray.game-mode-state", Label(_shell.GameMode.Override)));
        for (var i = 0; i < Math.Min(tip.Length, 127); i++) d.szTip[i] = tip[i];
        return d;
    }

    /// <summary>Right after signing in the taskbar may be there and not take icons yet: a few more tries, two seconds apart.</summary>
    void Add(int tries = 15)
    {
        var d = Data(Native.NIF_MESSAGE | Native.NIF_ICON | Native.NIF_TIP);
        _later?.Stop();
        if (Native.Shell_NotifyIcon(Native.NIM_ADD, ref d) || tries == 0 || _gone) return;
        _later = new DispatcherTimer(TimeSpan.FromSeconds(2), DispatcherPriority.Background, (_, _) => Add(tries - 1), _w.Dispatcher);
    }
    void UpdateTip() { var d = Data(Native.NIF_TIP | Native.NIF_ICON); Native.Shell_NotifyIcon(Native.NIM_MODIFY, ref d); }

    nint Hook(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == CallbackMessage)
        {
            handled = true;
            var ev = (int)(lParam & 0xFFFF);
            if (ev == Native.WM_LBUTTONUP) _shell.ToggleFromTray();
            else if (ev == Native.WM_RBUTTONUP) ShowMenu();
        }
        else if ((uint)msg == _taskbarCreated) Add();
        return 0;
    }

    void ShowMenu()
    {
        _w.EnableKeyboard(); // menus need a foreground owner to dismiss on outside click
        // No placement target: the menu would take the notch window's DPI, wrong when the notch is on another monitor.
        var m = new ContextMenu { Placement = PlacementMode.MousePoint };
        if (_shell.Mode != ShellMode.GameBar)
        {
            var open = Item(L.T("tray.open-bisel"), () => { _shell.OpenPanel(); });
            open.InputGestureText = _shortcuts.Find("toggle")?.Gesture ?? "";
            m.Items.Add(open);
        }
        m.Items.Add(Item(L.T("tray.settings"), () => _shell.OpenSettings()));
        foreach (var action in _shell.QuickActions.Items)
        {
            try { if (action.TrayFactory?.Invoke() is { } item) m.Items.Add(item); }
            catch (Exception ex) { Log.Warn($"Tray action '{action.Id}' failed", ex); }
        }
        m.Items.Add(new Separator());
        m.Items.Add(new MenuItem { Header = L.T("tray.game-mode"), Style = (Style)Application.Current.FindResource("MenuHeader") });
        foreach (var o in Enum.GetValues<GameModeOverride>())
        {
            var mode = o;
            var it = Item(Label(o), () => { _shell.GameMode.Override = mode; });
            it.IsChecked = _shell.GameMode.Override == o;
            m.Items.Add(it);
        }
        m.Items.Add(new Separator());
        m.Items.Add(Item(L.T("tray.quit-bisel"), _exit));
        // Keep keyboard focus if "Open panel" was chosen, so Esc and an outside click dismiss the panel.
        m.Closed += (_, _) => { if (_shell.Mode != ShellMode.Expanded) _w.DisableKeyboard(); };
        m.IsOpen = true;
    }

    static string Label(GameModeOverride o) => o switch { GameModeOverride.ForceOn => L.T("tray.on"), GameModeOverride.ForceOff => L.T("tray.off"), _ => L.T("tray.auto") };

    static MenuItem Item(string header, Action click)
    {
        var i = new MenuItem { Header = header };
        i.Click += (_, _) => { click(); };
        return i;
    }

    public void Dispose()
    {
        _gone = true;
        _later?.Stop();
        var d = Data(0);
        Native.Shell_NotifyIcon(Native.NIM_DELETE, ref d);
        if (_icon != 0) { Native.DestroyIcon(_icon); _icon = 0; }
        if (_iconActive != 0) { Native.DestroyIcon(_iconActive); _iconActive = 0; }
    }
}
