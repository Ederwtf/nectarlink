namespace Bisel.Core;

public static class Paths
{
    /// <summary>%APPDATA%\Bisel, or the full path in BISEL_DATA_DIR (parallel test runs).</summary>
    public static readonly string DataDir = Directory.CreateDirectory(
        Environment.GetEnvironmentVariable("BISEL_DATA_DIR") is { Length: > 0 } d
            ? Path.GetFullPath(d)
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Bisel")).FullName;

    public static readonly string LogDir = Directory.CreateDirectory(Path.Combine(DataDir, "logs")).FullName;
}
