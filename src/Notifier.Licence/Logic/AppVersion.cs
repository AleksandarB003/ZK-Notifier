using System.Reflection;

namespace Notifier.Licence.Logic;

/// <summary>
/// Verzija koju prikazuje About dijalog, iz istog izvora kao metadata .exe-a.
/// </summary>
public static class AppVersion
{
    public static string Display => GetDisplayVersion();

    public static string GetDisplayVersion()
    {
        var assembly = typeof(AppVersion).Assembly;
        var informational = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        if (!string.IsNullOrWhiteSpace(informational))
        {
            var plusIndex = informational.IndexOf('+');
            if (plusIndex >= 0)
                informational = informational[..plusIndex];
            if (!string.IsNullOrWhiteSpace(informational))
                return informational.Trim();
        }

        var version = assembly.GetName().Version;
        return version is null
            ? "1.0.0"
            : $"{version.Major}.{version.Minor}.{version.Build}";
    }
}
