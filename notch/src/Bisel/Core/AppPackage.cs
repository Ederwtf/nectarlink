namespace Bisel.Core;

/// <summary>Where this program is.</summary>
public static class AppPackage
{
    /// <summary>The path other programs use to run Bisel (agent hooks).</summary>
    public static string CommandPath => Environment.ProcessPath!;
}
