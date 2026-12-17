using System.IO;
using System.Text.Json;
using Notifier.Licence.Logic;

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

    public string FilePath => _filePath;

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

        var tempPath = _filePath + ".tmp";
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, _filePath, overwrite: true);
    }

    public static bool TryValidate(AppSettings settings, out List<string> errors)
    {
        errors = new List<string>();

        if (settings is null)
        {
            errors.Add("Podesavanja ne mogu biti prazna.");
            return false;
        }

        if (!UrlPolicy.TryValidateServiceUrl(settings.BaseUrl, out _, out var urlError))
            errors.Add(urlError!);

        if (settings.IntervalSeconds < MinIntervalSeconds || settings.IntervalSeconds > MaxIntervalSeconds)
        {
            errors.Add($"Interval mora biti izmedju {MinIntervalSeconds} i {MaxIntervalSeconds} sekundi.");
        }

        if (settings.QuietHoursStartMinutes is < 0 or >= QuietHoursPolicy.MinutesPerDay ||
            settings.QuietHoursEndMinutes is < 0 or >= QuietHoursPolicy.MinutesPerDay)
        {
            errors.Add("Quiet hours vreme mora biti između 00:00 i 23:59.");
        }
        else if (settings.QuietHoursEnabled &&
                 settings.QuietHoursStartMinutes == settings.QuietHoursEndMinutes)
        {
            errors.Add("Početak i kraj quiet hours ne mogu biti isto vreme.");
        }

        return errors.Count == 0;
    }

    /// <summary>
    /// Upozorenja koja ne blokiraju čuvanje podešavanja (npr. HTTP ka spoljnom serveru).
    /// </summary>
    public static List<string> GetWarnings(AppSettings settings)
    {
        var warnings = new List<string>();

        if (settings is not null &&
            Uri.TryCreate(settings.BaseUrl?.Trim(), UriKind.Absolute, out var uri) &&
            uri.Scheme == Uri.UriSchemeHttp &&
            !uri.IsLoopback)
        {
            warnings.Add(
                "Adresa servisa koristi HTTP (nije šifrovana). Preporučuje se HTTPS, osim za lokalni razvoj (localhost).");
        }

        return warnings;
    }

    public static AppSettings Normalize(AppSettings settings)
    {
        return new AppSettings
        {
            BaseUrl = (settings.BaseUrl ?? string.Empty).Trim().TrimEnd('/'),
            IntervalSeconds = settings.IntervalSeconds,
            StartWithWindows = settings.StartWithWindows,
            MorningSummaryEnabled = settings.MorningSummaryEnabled,
            NotificationsEnabled = settings.NotificationsEnabled,
            SoundEnabled = settings.SoundEnabled,
            QuietHoursEnabled = settings.QuietHoursEnabled,
            QuietHoursStartMinutes = settings.QuietHoursStartMinutes,
            QuietHoursEndMinutes = settings.QuietHoursEndMinutes
        };
    }
}
