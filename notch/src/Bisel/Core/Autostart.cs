using System.ComponentModel;
using System.Diagnostics;
using System.Security.Principal;
using System.Text;
using System.Xml.Linq;
using Microsoft.Win32;

namespace Bisel.Core;

/// <summary>
/// Opens Bisel when the user signs in. Windows opens what the <c>Run</c> key names one after the other, and may wait half a minute for each to settle, so the last
/// one comes minutes late. A task of the user's own starts at once. It needs no administrator, as its trigger names this user and nobody else. Where Windows does
/// not take the task, the entry in the <c>Run</c> key stays and does the same, later.
/// </summary>
public static class Autostart
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run", Name = "Bisel";
    /// <summary>The task may come before the desktop does; it gives it a moment.</summary>
    const string Delay = "PT3S";
    static Task _last = Task.CompletedTask;

    static string Entry => $"\"{Environment.ProcessPath}\"";

    /// <summary>The setting changed. The entry is written at once, and the task takes its place when Windows has taken it. Call on the UI thread.</summary>
    public static void Set(bool on)
    {
        Write(on ? Entry : null);
        Then(() => { if (on) Trade(); else Forget(); });
    }

    /// <summary>At the start, with the setting on: an entry of this very program, from before there was a task, becomes one. One that was turned off in the Task
    /// Manager, or that opens another copy, is left as it is. Call on the UI thread.</summary>
    public static void Modernize() => Then(() => { if (Read() == Entry && !TurnedOff()) Trade(); });

    /// <summary>One after the other, off the UI thread, so the last word is the user's last.</summary>
    static void Then(Action what) => _last = _last.ContinueWith(_ =>
    {
        try { what(); }
        catch (Exception ex) { Log.Warn("Autostart failed", ex); }
    }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);

    static void Trade()
    {
        using var me = WindowsIdentity.GetCurrent();
        if (me.User?.Value is not { } sid || Environment.ProcessPath is not { } exe || !Register(TaskName(sid), Definition(exe, sid))) return;
        Write(null);
        Log.Info("Starts with Windows through a task of its own");
    }

    static void Forget()
    {
        using var me = WindowsIdentity.GetCurrent();
        if (me.User?.Value is { } sid && Exists(TaskName(sid))) Remove(TaskName(sid));
    }

    internal static bool Register(string name, string definition)
    {
        var file = Path.Combine(Path.GetTempPath(), $"bisel-{Guid.NewGuid():N}.xml");
        try
        {
            File.WriteAllText(file, definition, Encoding.Unicode); // with its byte order mark, as the first line says
            return Schtasks("/Create", "/TN", name, "/XML", file, "/F");
        }
        finally { File.Delete(file); }
    }

    internal static bool Exists(string name) => Schtasks("/Query", "/TN", name);
    internal static bool Remove(string name) => Schtasks("/Delete", "/TN", name, "/F");

    /// <summary>Each user of the computer has a task of their own, and the names share one folder.</summary>
    internal static string TaskName(string sid) => $"{Name}-{sid}";

    /// <summary>The task: for this user only, with no more rights than they have, also on battery, for as long as it likes. A task has a low priority unless it says
    /// so, and only 4 is that of a program opened by hand: with 5, Windows takes its memory away first.</summary>
    internal static string Definition(string exe, string sid)
    {
        XNamespace ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";
        XElement E(string name, params object[] inside) => new(ns + name, inside);
        return "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n" + E("Task", new XAttribute("version", "1.2"),
            E("RegistrationInfo", E("Description", "Opens Bisel when you sign in. Turn it off in Bisel: Settings, General, Start with Windows.")),
            E("Triggers", E("LogonTrigger", E("Enabled", "true"), E("UserId", sid), E("Delay", Delay))),
            E("Principals", E("Principal", new XAttribute("id", "Author"), E("UserId", sid), E("LogonType", "InteractiveToken"), E("RunLevel", "LeastPrivilege"))),
            E("Settings", E("MultipleInstancesPolicy", "IgnoreNew"), E("DisallowStartIfOnBatteries", "false"), E("StopIfGoingOnBatteries", "false"),
                E("ExecutionTimeLimit", "PT0S"), E("Priority", "4")),
            E("Actions", new XAttribute("Context", "Author"), E("Exec", E("Command", $"\"{exe}\""), E("WorkingDirectory", Path.GetDirectoryName(exe)!))));
    }

    static bool Schtasks(params string[] args)
    {
        var info = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe"), args)
            { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        try
        {
            using var p = Process.Start(info)!;
            var (_, error) = (p.StandardOutput.ReadToEndAsync(), p.StandardError.ReadToEndAsync());
            if (!p.WaitForExit(20_000)) { p.Kill(); Log.Warn($"schtasks {args[0]} did not answer"); return false; }
            if (p.ExitCode != 0 && args[0] != "/Query") Log.Warn($"schtasks {args[0]} failed ({p.ExitCode}): {error.Result.Trim()}");
            return p.ExitCode == 0;
        }
        catch (Win32Exception ex) { Log.Warn($"schtasks is not there (0x{ex.NativeErrorCode:X})"); return false; }
    }

    static string? Read()
    {
        using var k = Registry.CurrentUser.OpenSubKey(RunKey);
        return k?.GetValue(Name) as string;
    }

    static void Write(string? entry)
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(RunKey, true);
            if (k is null) return;
            if (entry is not null) k.SetValue(Name, entry);
            else k.DeleteValue(Name, false);
        }
        catch (Exception ex) { Log.Warn("Autostart failed", ex); }
    }

    /// <summary>Turned off in the Task Manager or in Windows' settings: an odd first byte.</summary>
    static bool TurnedOff()
    {
        using var k = Registry.CurrentUser.OpenSubKey(ApprovedKey);
        return k?.GetValue(Name) is byte[] { Length: > 0 } note && (note[0] & 1) == 1;
    }
}
