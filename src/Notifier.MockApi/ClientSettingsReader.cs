using System.IO;
using System.Text.Json;

namespace Notifier.MockApi;

/// <summary>
/// Čita IntervalSeconds iz podešavanja Licence Notifier aplikacije
/// (%AppData%\LicenceNotifier\settings.json), da bi demo stranica na /licence
/// koristila isti interval osvežavanja kao aplikacija.
/// </summary>
public static class ClientSettingsReader
{
    public const int DefaultIntervalSeconds = 60;
    public const int MinIntervalSeconds = 5;
    public const int MaxIntervalSeconds = 86400;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "LicenceNotifier",
        "settings.json");

    public static int GetRefreshIntervalSeconds()
    {
        try
        {
            if (!File.Exists(SettingsPath))
                return DefaultIntervalSeconds;

            var json = File.ReadAllText(SettingsPath);
            var dto = JsonSerializer.Deserialize<ClientSettingsDto>(json, JsonOptions);
            if (dto?.IntervalSeconds is int value)
                return Math.Clamp(value, MinIntervalSeconds, MaxIntervalSeconds);
        }
        catch
        {
            // neispravan ili nedostupan fajl -> podrazumevani interval
        }

        return DefaultIntervalSeconds;
    }

    private sealed class ClientSettingsDto
    {
        public int? IntervalSeconds { get; set; }
    }
}
