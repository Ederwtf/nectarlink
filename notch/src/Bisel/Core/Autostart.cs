using Microsoft.Win32;

namespace Bisel.Core;

public static class Autostart
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static void Set(bool on)
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(RunKey, true);
            if (k is null) return;
            if (on) k.SetValue("Bisel", $"\"{Environment.ProcessPath}\"");
            else k.DeleteValue("Bisel", false);
        }
        catch (Exception ex) { Log.Warn("Autostart failed", ex); }
    }
}
