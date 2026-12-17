using System.IO;
using System.Text.Json;

namespace Notifier.Licence.Logic;

/// <summary>
/// Stanje koje treba da preživi restart aplikacije (npr. datum kada je
/// jutarnji pregled već prikazan).
/// </summary>
public sealed class AppState
{
    public DateTime? MorningSummaryShownDate { get; set; }
    public bool Paused { get; set; }
    public DateTimeOffset? MuteUntil { get; set; }
}

public sealed class AppStateStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly string? _filePath;

    public AppStateStore(string? filePath = null)
    {
        _filePath = filePath;
    }

    public AppState Load()
    {
        if (string.IsNullOrWhiteSpace(_filePath))
            return new AppState();

        try
        {
            if (!File.Exists(_filePath))
                return new AppState();

            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<AppState>(json, JsonOptions) ?? new AppState();
        }
        catch
        {
            return new AppState();
        }
    }

    public void Save(AppState state)
    {
        if (string.IsNullOrWhiteSpace(_filePath))
            return;

        try
        {
            var directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            var tempPath = _filePath + ".tmp";
            File.WriteAllText(tempPath, JsonSerializer.Serialize(state, JsonOptions));
            File.Move(tempPath, _filePath, overwrite: true);
        }
        catch
        {
            // stanje nije kritično za rad aplikacije
        }
    }
}
