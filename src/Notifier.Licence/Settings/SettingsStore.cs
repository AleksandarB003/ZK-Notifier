using System.IO;
using System.Text.Json;

namespace Notifier.Licence.Settings;

/// <summary>
/// Cuvanje i validacija podesavanja u %AppData%\LicenceNotifier\settings.json.
/// </summary>
public sealed class SettingsStore
{
    public const int MinIntervalSeconds = 5;
    public const int MaxIntervalSeconds = 86400;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _filePath;

    public SettingsStore(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("Putanja do fajla je obavezna.", nameof(filePath));

        _filePath = filePath;
    }

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "LicenceNotifier",
        "settings.json");

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(_filePath))
                return new AppSettings();

            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        File.WriteAllText(_filePath, JsonSerializer.Serialize(settings, JsonOptions));
    }

    public static bool TryValidate(AppSettings settings, out List<string> errors)
    {
        errors = new List<string>();

        if (settings is null)
        {
            errors.Add("Podesavanja ne mogu biti prazna.");
            return false;
        }

        if (!Uri.TryCreate(settings.BaseUrl?.Trim(), UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            errors.Add("Adresa servisa mora biti validan http ili https URL.");
        }

        if (settings.IntervalSeconds < MinIntervalSeconds || settings.IntervalSeconds > MaxIntervalSeconds)
        {
            errors.Add($"Interval mora biti izmedju {MinIntervalSeconds} i {MaxIntervalSeconds} sekundi.");
        }

        return errors.Count == 0;
    }

    public static AppSettings Normalize(AppSettings settings)
    {
        return new AppSettings
        {
            BaseUrl = (settings.BaseUrl ?? string.Empty).Trim().TrimEnd('/'),
            IntervalSeconds = settings.IntervalSeconds,
            StartWithWindows = settings.StartWithWindows,
            MorningSummaryEnabled = settings.MorningSummaryEnabled,
            NotificationsEnabled = settings.NotificationsEnabled
        };
    }
}
