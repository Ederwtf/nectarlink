using System.Diagnostics;
using System.Reflection;

namespace Bisel.Tests;

/// <summary>A check: a static method that throws when something is not as it should be.</summary>
[AttributeUsage(AttributeTargets.Method)]
sealed class CheckAttribute(string says) : Attribute { public string Says => says; }

/// <summary>This cannot be checked here, and why.</summary>
sealed class SkipException(string why) : Exception(why);

static class Expect
{
    public static void That(bool ok, string what) { if (!ok) throw new InvalidOperationException(what); }
    public static void Same<T>(T expected, T actual, string what) { if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new InvalidOperationException($"{what}: {actual}, not {expected}"); }
    public static void Near(double expected, double actual, double by, string what) { if (!(Math.Abs(expected - actual) <= by)) throw new InvalidOperationException($"{what}: {actual:0.####}, not {expected:0.####} ± {by}"); }
    public static T Throws<T>(Action run, string what) where T : Exception
    {
        try { run(); } catch (T ex) { return ex; }
        throw new InvalidOperationException($"{what}: no {typeof(T).Name}");
    }
}

static class Runner
{
    /// <summary>Where the checks put what they drew, or null.</summary>
    public static string? Pictures { get; private set; }

    [STAThread]
    static int Main(string[] args)
    {
        // Never the user's own settings.
        var data = Directory.CreateTempSubdirectory("bisel-tests-").FullName;
        Environment.SetEnvironmentVariable("BISEL_DATA_DIR", data);
        Pictures = args.FirstOrDefault(a => a.StartsWith("pictures="))?[9..];
        if (Pictures is not null) Directory.CreateDirectory(Pictures);
        var only = args.Where(a => !a.Contains('=')).ToArray();
        int failed = 0, skipped = 0, passed = 0;
        foreach (var m in Assembly.GetExecutingAssembly().GetTypes().OrderBy(t => t.Name).SelectMany(t => t.GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)))
        {
            if (m.GetCustomAttribute<CheckAttribute>() is not { } check) continue;
            var name = $"{m.DeclaringType!.Name}.{m.Name}";
            if (only.Length > 0 && !only.Any(o => name.Contains(o, StringComparison.OrdinalIgnoreCase))) continue;
            var time = Stopwatch.StartNew();
            string how;
            try { m.Invoke(null, null); how = "ok"; passed++; }
            catch (TargetInvocationException ex) when (ex.InnerException is SkipException skip) { how = $"SKIPPED ({skip.Message})"; skipped++; }
            catch (TargetInvocationException ex) { how = $"FAILED\n      {ex.InnerException!.Message}{(ex.InnerException is InvalidOperationException ? "" : "\n" + ex.InnerException.StackTrace)}"; failed++; }
            Console.WriteLine($"{(how == "ok" ? "  " : "! ")}{name,-34} {check.Says}: {how} ({time.ElapsedMilliseconds} ms)");
        }
        Console.WriteLine($"{passed} passed, {failed} failed, {skipped} skipped");
        try { Directory.Delete(data, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        return failed;
    }
}
