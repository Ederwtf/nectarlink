using System.Security.Principal;
using System.Xml.Linq;
using Bisel.Core;

namespace Bisel.Tests;

static class AutostartChecks
{
    [Check("the sign-in task opens this very file, for this user alone, also on battery and without an end")]
    static void Definition()
    {
        const string sid = "S-1-5-21-1-2-3-1001", exe = @"C:\Users\Ana & Eva\Mi <app>\Bisel.exe";
        XNamespace ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";
        var task = XDocument.Parse(Autostart.Definition(exe, sid)).Root!;
        string Of(params string[] path) => path.Aggregate(task, (e, name) => e.Element(ns + name) ?? throw new InvalidOperationException($"no {string.Join('/', path)}")).Value;
        Expect.Same($"\"{exe}\"", Of("Actions", "Exec", "Command"), "the program, in quotes");
        Expect.Same(@"C:\Users\Ana & Eva\Mi <app>", Of("Actions", "Exec", "WorkingDirectory"), "its folder");
        // Without its user, the trigger means everybody's signing in, and that takes an administrator.
        Expect.Same(sid, Of("Triggers", "LogonTrigger", "UserId"), "whose signing in");
        Expect.Same(sid, Of("Principals", "Principal", "UserId"), "who runs it");
        Expect.Same("LeastPrivilege", Of("Principals", "Principal", "RunLevel"), "rights");
        foreach (var (name, value) in new[] { ("DisallowStartIfOnBatteries", "false"), ("StopIfGoingOnBatteries", "false"), ("ExecutionTimeLimit", "PT0S"), ("Priority", "5") })
            Expect.Same(value, Of("Settings", name), name);
    }

    [Check("Windows takes the sign-in task, and lets go of it")]
    static void Taken()
    {
        using var me = WindowsIdentity.GetCurrent();
        // A name of its own and a harmless program: the user's own task is not touched, and one left behind would do nothing.
        var name = $"Bisel-check-{Guid.NewGuid():N}";
        var definition = Autostart.Definition(Path.Combine(Environment.SystemDirectory, "where.exe"), me.User!.Value);
        try
        {
            Expect.That(Autostart.Register(name, definition), "Windows did not take it; the log says why");
            Expect.That(Autostart.Exists(name), "it is not there");
        }
        finally { Expect.That(Autostart.Remove(name), "it does not go"); }
        if (WindowChecks.OnWine) throw new SkipException("Wine takes the task and lets go of it, but cannot be asked whether it is there");
        Expect.That(!Autostart.Exists(name), "it is still there");
    }
}
