using System.IO;
using Notifier.Licence.Logic;

namespace Notifier.Licence.Tests;

public class NotificationHistoryTests
{
    private static string NewTempDirectory()
    {
        var dir = Path.Combine(Path.GetTempPath(), "notifier-history-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    [Fact]
    public void Add_KeepsNewestFirst_AndLimitsToMaxEntries()
    {
        var history = new NotificationHistory();

        for (var i = 1; i <= NotificationHistory.MaxEntries + 5; i++)
            history.Add(new NotificationHistoryEntry(DateTimeOffset.Now, "t", $"msg-{i}", "https://example.com"));

        Assert.Equal(NotificationHistory.MaxEntries, history.Entries.Count);
        Assert.Equal($"msg-{NotificationHistory.MaxEntries + 5}", history.Entries[0].Message);
        Assert.Equal($"msg-{6}", history.Entries[^1].Message);
    }

    [Fact]
    public void SaveAndLoad_RoundTrips_AndClearPersists()
    {
        var dir = NewTempDirectory();
        try
        {
            var path = Path.Combine(dir, "history.json");
            var first = new NotificationHistory(path);
            first.Add(new NotificationHistoryEntry(
                new DateTimeOffset(2026, 12, 17, 10, 0, 0, TimeSpan.FromHours(1)),
                "Licence Notifier",
                "Test poruka",
                "https://example.com/licence"));

            var second = new NotificationHistory(path);
            var entry = Assert.Single(second.Entries);
            Assert.Equal("Test poruka", entry.Message);
            Assert.Equal("https://example.com/licence", entry.TargetUrl);

            second.Clear();
            Assert.Empty(new NotificationHistory(path).Entries);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void CorruptFile_LoadsAsEmpty()
    {
        var dir = NewTempDirectory();
        try
        {
            var path = Path.Combine(dir, "history.json");
            File.WriteAllText(path, "{ ovo nije json");

            var history = new NotificationHistory(path);

            Assert.Empty(history.Entries);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
