using System.Text;

namespace Solstice.Core.Services;

public static class AppPaths
{
    public static string DataRoot { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SolsticeDesktop");

    public static string SettingsFile => Path.Combine(DataRoot, "settings.json");
    public static string WorldStateFile => Path.Combine(DataRoot, "worldstate.json");
    public static string LogsDir => Path.Combine(DataRoot, "logs");
    public static string AudioCacheDir => Path.Combine(DataRoot, "audio");
    public static string WallpaperCacheDir => Path.Combine(DataRoot, "wallpapers");

    public static void EnsureDirectories()
    {
        Directory.CreateDirectory(DataRoot);
        Directory.CreateDirectory(LogsDir);
        Directory.CreateDirectory(AudioCacheDir);
        Directory.CreateDirectory(WallpaperCacheDir);
    }
}

public static class AppLogger
{
    private static readonly object SyncLock = new();
    private static string LogFilePath => Path.Combine(AppPaths.LogsDir, $"solstice-{DateTime.Now:yyyy-MM-dd}.log");

    public static void Info(string message) => Write("INFO", message);
    public static void Warn(string message) => Write("WARN", message);
    public static void Error(string message, Exception? ex = null)
    {
        var full = ex is null ? message : $"{message} | {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}";
        Write("ERROR", full);
    }

    private static void Write(string level, string message)
    {
        try
        {
            AppPaths.EnsureDirectories();
            var line = $"[{DateTime.Now:HH:mm:ss.fff}] [{level}] {message}{Environment.NewLine}";
            lock (SyncLock)
            {
                File.AppendAllText(LogFilePath, line, Encoding.UTF8);
            }
        }
        catch
        {
            // Never crash on logging failure
        }
    }
}
