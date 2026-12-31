using System.Text.Json;
using Bisel.Theme.Liquid;

namespace Bisel.Tests;

/// <summary>config.json and the folder it is in.</summary>
static class ConfigChecks
{
    [Check("the file it writes itself means the standard glass")]
    static void Template() => Expect.Same(GlassConfig.Standard, GlassConfig.Parse(GlassConfig.Template), "the template");

    [Check("numbers stay in their ranges, comments and trailing commas are fine, a typing mistake is told")]
    static void Ranges()
    {
        var c = GlassConfig.Parse("""{ "refraction": 99, "edge": -3, "blur": 1e9, "colorSplit": 0.1, /* so */ "tint": 500, "cornerRadius": 1, "eco": true, }""");
        Expect.Same(new GlassConfig { Refraction = 1.5, Edge = 4, Blur = 24, ColorSplit = 0.1, Tint = 100, CornerRadius = 12, Eco = true }, c, "ranges");
        Expect.Throws<JsonException>(() => GlassConfig.Parse("""{ "refracton": 1 }"""), "a name it does not know");
        Expect.Throws<JsonException>(() => GlassConfig.Parse("{ \"blur\": "), "half a file");
    }

    [Check("null follows Settings, a value goes before it")]
    static void Settings()
    {
        var look = GlassConfig.Standard.Look(tint: 80, adapts: true, eco: true);
        Expect.That(look.Eco && look.Adapts && look.White == LiquidOptics.White(80), "what Settings says");
        look = new GlassConfig { Tint = 10, Eco = false }.Look(tint: 80, adapts: false, eco: true);
        Expect.That(!look.Eco && look.White == LiquidOptics.White(10), "what the file says");
    }

    [Check("every save counts at once; with a mistake the last good one goes on")]
    static void Live()
    {
        var folder = Path.Combine(Path.GetTempPath(), "bisel-glass-" + Guid.NewGuid().ToString("N"));
        using var changed = new AutoResetEvent(false);
        using var tuning = new GlassTuning(folder, null);
        tuning.Changed += () => changed.Set();
        try
        {
            tuning.Start();
            Until(() => File.Exists(tuning.ConfigPath), "config.json");
            Thread.Sleep(300);
            void Save(string text) => File.WriteAllText(tuning.ConfigPath, text);

            Save("""{ "blur": 12 }""");
            Expect.That(changed.WaitOne(4000), "the first save was not seen");
            Expect.Same(12.0, tuning.Config.Blur, "blur");

            Save("""{ "blur": 12, "edge": }""");
            Expect.That(changed.WaitOne(4000), "the mistake was not told");
            Expect.Same(12.0, tuning.Config.Blur, "blur after the mistake");
            Expect.That(tuning.Problem?.Contains("config.json") == true, "what is wrong");

            // As many editors do: a new file takes the old one's place.
            File.WriteAllText(tuning.ConfigPath + ".tmp", """{ "blur": 3, "eco": true }""");
            File.Move(tuning.ConfigPath + ".tmp", tuning.ConfigPath, overwrite: true);
            Expect.That(changed.WaitOne(4000), "the new file was not seen");
            Expect.That(tuning is { Problem: null, Config: { Blur: 3, Eco: true } }, "the new file");

            File.Delete(tuning.ConfigPath);
            Expect.That(changed.WaitOne(4000), "that it is gone was not seen");
            Expect.Same(GlassConfig.Standard, tuning.Config, "without a file");

            var version = LiquidCode.Current.Version;
            File.WriteAllText(Path.Combine(folder, GlassTuning.ShaderName), LiquidCode.Source + "\n// mine\n");
            Until(() => LiquidCode.Current.Version > version, "the user's own shader");
        }
        finally { LiquidCode.Use(null); try { Directory.Delete(folder, true); } catch (IOException) { } }
    }

    static void Until(Func<bool> so, string what)
    {
        for (var i = 0; i < 600; i++) { if (so()) return; Thread.Sleep(10); }
        throw new InvalidOperationException($"{what} did not come");
    }
}
