using System.Reflection;
using Bisel.Core;

namespace Bisel.Theme.Liquid;

/// <summary>
/// The compiled shader. It is the one inside the program, or the user's own copy of it. Another one is compiled away from the glass's thread and takes over only as a
/// whole: with a mistake in it, the last good one goes on, and nothing of it ever reaches the graphics card.
/// </summary>
internal static class LiquidCode
{
    const string Resource = "Bisel.LiquidGlass.hlsl";
    /// <summary>In the order <see cref="LiquidRenderer.Refresh"/> takes them.</summary>
    static readonly (string Entry, string Profile)[] Entries = [("FullScreen", "vs_4_0"), ("Copy", "ps_5_0"), ("Same", "ps_5_0"), ("Bright", "ps_5_0"), ("First", "ps_5_0"), ("Half", "ps_5_0"), ("Blur", "ps_5_0"), ("Glass", "ps_5_0")];

    static readonly Lock Gate = new();
    static (byte[][] Code, int Version)? _current;
    static byte[][]? _own;
    static string? _source;

    /// <summary>Another shader is ready. On any thread.</summary>
    public static event Action? Changed;

    /// <summary>The program's own shader, as text.</summary>
    public static string Source
    {
        get
        {
            using var s = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(Resource) ?? throw new InvalidOperationException(Resource));
            return s.ReadToEnd();
        }
    }

    /// <summary>What to draw with, and a number that grows with every change. The first call compiles the program's own shader, unless the user's was there before.</summary>
    public static (byte[][] Code, int Version) Current
    {
        get { lock (Gate) return _current ??= (Own(), 1); }
    }

    static byte[][] Own() => _own ??= Compile(Source);
    /// <summary>All parts at once, each on a thread of its own: most of the time goes into Glass.</summary>
    /// <exception cref="InvalidOperationException">A mistake; the first one in the order of the parts.</exception>
    static byte[][] Compile(string source)
    {
        var code = new byte[Entries.Length][];
        var wrong = new InvalidOperationException?[Entries.Length];
        Parallel.For(0, Entries.Length, i =>
        {
            try { code[i] = Direct3D.Compile(source, Entries[i].Entry, Entries[i].Profile); }
            catch (InvalidOperationException ex) { wrong[i] = ex; }
        });
        return wrong.FirstOrDefault(w => w is not null) is { } first ? throw first : code;
    }

    /// <summary>Compiles <paramref name="source"/> (null: the program's own) and hands it to the running glass.</summary>
    /// <returns>What is wrong with it, or null. With a mistake nothing changes.</returns>
    public static string? Use(string? source)
    {
        lock (Gate) if (source == _source) return null;
        byte[][] code;
        try { code = source is null ? [] : Compile(source); }
        catch (InvalidOperationException ex) { return ex.Message.Trim(); }
        lock (Gate)
        {
            _source = source;
            _current = (source is null ? Own() : code, (_current?.Version ?? 1) + 1);
        }
        Changed?.Invoke();
        return null;
    }
}
