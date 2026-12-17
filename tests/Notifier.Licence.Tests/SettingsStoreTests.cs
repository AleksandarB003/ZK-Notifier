using System.IO;
using Notifier.Licence.Settings;

namespace Notifier.Licence.Tests;

public class SettingsStoreTests
{
    [Fact]
    public void Defaults_AreAllEnabled_AndLocalhost()
    {
        var settings = new AppSettings();

        Assert.Equal("http://localhost:5170", settings.BaseUrl);
        Assert.Equal(60, settings.IntervalSeconds);
        Assert.True(settings.StartWithWindows);
        Assert.True(settings.MorningSummaryEnabled);
        Assert.True(settings.NotificationsEnabled);
        Assert.True(settings.SoundEnabled);
        Assert.False(settings.QuietHoursEnabled);
        Assert.Equal(22 * 60, settings.QuietHoursStartMinutes);
        Assert.Equal(7 * 60, settings.QuietHoursEndMinutes);
    }

    [Theory]
    [InlineData("http://localhost:5170", true)]
    [InlineData("https://example.com/api", true)]
    [InlineData("", false)]
    [InlineData("nije-url", false)]
    [InlineData("ftp://example.com", false)]
    [InlineData("localhost:5170", false)]
    public void Validate_ChecksUrl(string url, bool expected)
    {
        var settings = new AppSettings { BaseUrl = url, IntervalSeconds = 60 };

        Assert.Equal(expected, SettingsStore.TryValidate(settings, out _));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(0)]
    [InlineData(86401)]
    public void Validate_RejectsIntervalOutOfRange(int interval)
    {
        Assert.False(SettingsStore.TryValidate(
            new AppSettings { BaseUrl = "http://localhost:5170", IntervalSeconds = interval },
            out _));
    }

    [Fact]
    public void Validate_RejectsUnsafeQuietHoursValues()
    {
        Assert.False(SettingsStore.TryValidate(
            new AppSettings { QuietHoursStartMinutes = -1 },
            out _));
        Assert.False(SettingsStore.TryValidate(
            new AppSettings { QuietHoursEndMinutes = 1440 },
            out _));
        Assert.False(SettingsStore.TryValidate(
            new AppSettings
            {
                QuietHoursEnabled = true,
                QuietHoursStartMinutes = 600,
                QuietHoursEndMinutes = 600
            },
            out _));
        Assert.True(SettingsStore.TryValidate(
            new AppSettings
            {
                QuietHoursEnabled = true,
                QuietHoursStartMinutes = 22 * 60,
                QuietHoursEndMinutes = 7 * 60
            },
            out _));
    }

    [Fact]
    public void Warnings_OnlyForInsecureNonLocalhostHttp()
    {
        Assert.Empty(SettingsStore.GetWarnings(new AppSettings { BaseUrl = "http://localhost:5170" }));
        Assert.Empty(SettingsStore.GetWarnings(new AppSettings { BaseUrl = "https://example.com/api" }));
        Assert.Single(SettingsStore.GetWarnings(new AppSettings { BaseUrl = "http://example.com/api" }));
    }

    [Fact]
    public void Normalize_TrimsUrlAndPreservesAllFlags()
    {
        var normalized = SettingsStore.Normalize(new AppSettings
        {
            BaseUrl = "  http://localhost:5170///  ",
            IntervalSeconds = 30,
            StartWithWindows = false,
            MorningSummaryEnabled = false,
            NotificationsEnabled = false,
            SoundEnabled = false,
            QuietHoursEnabled = true,
            QuietHoursStartMinutes = 21 * 60,
            QuietHoursEndMinutes = 6 * 60
        });

        Assert.Equal("http://localhost:5170", normalized.BaseUrl);
        Assert.Equal(30, normalized.IntervalSeconds);
        Assert.False(normalized.StartWithWindows);
        Assert.False(normalized.MorningSummaryEnabled);
        Assert.False(normalized.NotificationsEnabled);
        Assert.False(normalized.SoundEnabled);
        Assert.True(normalized.QuietHoursEnabled);
        Assert.Equal(21 * 60, normalized.QuietHoursStartMinutes);
        Assert.Equal(6 * 60, normalized.QuietHoursEndMinutes);
    }

    [Fact]
    public void SaveAndLoad_RoundTrips_WithoutLeavingTempFile()
    {
        var dir = Path.Combine(Path.GetTempPath(), "notifier-settings-tests", Guid.NewGuid().ToString("N"));
        try
        {
            var path = Path.Combine(dir, "settings.json");
            var store = new SettingsStore(path);

            store.Save(new AppSettings
            {
                BaseUrl = "http://localhost:9999",
                IntervalSeconds = 15,
                StartWithWindows = false,
                MorningSummaryEnabled = false,
                NotificationsEnabled = false,
                SoundEnabled = false,
                QuietHoursEnabled = true,
                QuietHoursStartMinutes = 23 * 60,
                QuietHoursEndMinutes = 6 * 60
            });

            var loaded = store.Load();

            Assert.Equal("http://localhost:9999", loaded.BaseUrl);
            Assert.Equal(15, loaded.IntervalSeconds);
            Assert.False(loaded.StartWithWindows);
            Assert.False(loaded.MorningSummaryEnabled);
            Assert.False(loaded.NotificationsEnabled);
            Assert.False(loaded.SoundEnabled);
            Assert.True(loaded.QuietHoursEnabled);
            Assert.Equal(23 * 60, loaded.QuietHoursStartMinutes);
            Assert.Equal(6 * 60, loaded.QuietHoursEndMinutes);
            Assert.False(File.Exists(path + ".tmp"));
        }
        finally
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void MissingOldFields_UseEnabledDefaults()
    {
        var dir = Path.Combine(Path.GetTempPath(), "notifier-settings-tests", Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "settings.json");
            File.WriteAllText(path, "{\"BaseUrl\":\"http://localhost:5170\",\"IntervalSeconds\":30}");

            var loaded = new SettingsStore(path).Load();

            Assert.Equal(30, loaded.IntervalSeconds);
            Assert.True(loaded.StartWithWindows);
            Assert.True(loaded.MorningSummaryEnabled);
            Assert.True(loaded.NotificationsEnabled);
            Assert.True(loaded.SoundEnabled);
            Assert.False(loaded.QuietHoursEnabled);
            Assert.Equal(22 * 60, loaded.QuietHoursStartMinutes);
            Assert.Equal(7 * 60, loaded.QuietHoursEndMinutes);
        }
        finally
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void CorruptFile_ReturnsDefaults()
    {
        var dir = Path.Combine(Path.GetTempPath(), "notifier-settings-tests", Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "settings.json");
            File.WriteAllText(path, "{ pokvareno");

            var loaded = new SettingsStore(path).Load();

            Assert.Equal("http://localhost:5170", loaded.BaseUrl);
            Assert.Equal(60, loaded.IntervalSeconds);
        }
        finally
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
    }
}
