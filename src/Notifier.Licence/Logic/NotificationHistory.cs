using System.IO;
using System.Text.Json;

namespace Notifier.Licence.Logic;

public sealed record NotificationHistoryEntry(
    DateTimeOffset Time,
    string Title,
    string Message,
    string TargetUrl);

/// <summary>
/// Istorija poslatih notifikacija (najnovije prve, najviše 50).
/// Opciono se čuva u JSON fajlu da preživi restart aplikacije.
/// </summary>
public sealed class NotificationHistory
{
    public const int MaxEntries = 50;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly List<NotificationHistoryEntry> _entries = new();
    private readonly string? _filePath;

    public NotificationHistory(string? filePath = null)
    {
        _filePath = filePath;
        Load();
    }

    public IReadOnlyList<NotificationHistoryEntry> Entries => _entries;

    public void Add(NotificationHistoryEntry entry)
    {
        _entries.Insert(0, entry);
        if (_entries.Count > MaxEntries)
            _entries.RemoveRange(MaxEntries, _entries.Count - MaxEntries);
        Save();
    }

    public void Clear()
    {
        _entries.Clear();
        Save();
    }

    private void Load()
    {
        if (string.IsNullOrWhiteSpace(_filePath))
            return;

        try
        {
            if (!File.Exists(_filePath))
                return;

            var json = File.ReadAllText(_filePath);
            var items = JsonSerializer.Deserialize<List<NotificationHistoryEntry>>(json, JsonOptions);
            if (items is null)
                return;

            _entries.Clear();
            _entries.AddRange(items.Take(MaxEntries));
        }
        catch
        {
            _entries.Clear();
        }
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(_filePath))
            return;

        try
        {
            var directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            var tempPath = _filePath + ".tmp";
            File.WriteAllText(tempPath, JsonSerializer.Serialize(_entries, JsonOptions));
            File.Move(tempPath, _filePath, overwrite: true);
        }
        catch
        {
            // istorija nije kritična za rad aplikacije
        }
    }
}
