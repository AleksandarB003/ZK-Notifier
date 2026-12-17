using System.IO;
using System.Text;

namespace Notifier.Licence.Logging;

/// <summary>
/// Minimalni lokalni log (bez osetljivih podataka) u
/// %AppData%\LicenceNotifier\logs\licence-notifier.log.
/// </summary>
public static class AppLog
{
    private const long MaxFileBytes = 1024 * 1024;

    private static readonly object Sync = new();
    private static readonly string LogDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "LicenceNotifier",
        "logs");

    public static string FilePath { get; } = Path.Combine(LogDirectory, "licence-notifier.log");

    public static void Write(string message)
    {
        try
        {
            lock (Sync)
            {
                Directory.CreateDirectory(LogDirectory);
                RotateIfNeeded();

                var line = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz} {message}{Environment.NewLine}";
                File.AppendAllText(FilePath, line, Encoding.UTF8);
            }
        }
        catch
        {
            // logovanje ne sme da obori aplikaciju
        }
    }

    public static void EnsureExists()
    {
        try
        {
            lock (Sync)
            {
                Directory.CreateDirectory(LogDirectory);
                if (!File.Exists(FilePath))
                    File.WriteAllText(FilePath, string.Empty, Encoding.UTF8);
            }
        }
        catch
        {
            // zanemari
        }
    }

    private static void RotateIfNeeded()
    {
        var info = new FileInfo(FilePath);
        if (!info.Exists || info.Length < MaxFileBytes)
            return;

        var oldPath = FilePath + ".old";
        if (File.Exists(oldPath))
            File.Delete(oldPath);

        File.Move(FilePath, oldPath);
    }
}
