using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace Notifier.Licence.Settings;

/// <summary>
/// Upravlja automatskim pokretanjem aplikacije sa Windows-om preko
/// HKCU\Software\Microsoft\Windows\CurrentVersion\Run (ne traži admin prava).
/// </summary>
public static class AutoStartManager
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "LicenceNotifier";

    public static bool IsEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
            return key?.GetValue(ValueName) is string value && !string.IsNullOrWhiteSpace(value);
        }
        catch
        {
            return false;
        }
    }

    public static void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true)
                        ?? throw new InvalidOperationException("Ne mogu da otvorim Run registry key.");

        if (enabled)
        {
            var exePath = ResolveExecutablePath();
            key.SetValue(ValueName, $"\"{exePath}\"", RegistryValueKind.String);
        }
        else
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }

    /// <summary>
    /// Vraća putanju do LicenceNotifier.exe (i kada se pokrene preko "dotnet run").
    /// </summary>
    public static string ResolveExecutablePath()
    {
        var processPath = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(processPath) &&
            !Path.GetFileNameWithoutExtension(processPath).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
        {
            return processPath;
        }

        return Path.ChangeExtension(Assembly.GetExecutingAssembly().Location, ".exe");
    }
}
