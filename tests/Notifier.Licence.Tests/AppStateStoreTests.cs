using System.IO;
using Notifier.Licence.Logic;

namespace Notifier.Licence.Tests;

public class AppStateStoreTests
{
    [Fact]
    public void MissingFile_ReturnsDefaultState()
    {
        var path = Path.Combine(Path.GetTempPath(), "notifier-state-tests", Guid.NewGuid().ToString("N"), "state.json");

        var state = new AppStateStore(path).Load();

        Assert.Null(state.MorningSummaryShownDate);
        Assert.False(state.Paused);
        Assert.Null(state.MuteUntil);
    }

    [Fact]
    public void SaveAndLoad_RoundTrips_ShownDateWithoutTempFile()
    {
        var dir = Path.Combine(Path.GetTempPath(), "notifier-state-tests", Guid.NewGuid().ToString("N"));
        try
        {
            var path = Path.Combine(dir, "state.json");
            var store = new AppStateStore(path);
            var date = new DateTime(2026, 12, 17);

            store.Save(new AppState { MorningSummaryShownDate = date });

            Assert.Equal(date, store.Load().MorningSummaryShownDate);
            Assert.False(File.Exists(path + ".tmp"));
        }
        finally
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void SaveAndLoad_RoundTrips_PauseAndMuteUntil()
    {
        var dir = Path.Combine(Path.GetTempPath(), "notifier-state-tests", Guid.NewGuid().ToString("N"));
        try
        {
            var path = Path.Combine(dir, "state.json");
            var store = new AppStateStore(path);
            var muteUntil = new DateTimeOffset(2026, 12, 18, 9, 30, 0, TimeSpan.FromHours(1));

            store.Save(new AppState
            {
                MorningSummaryShownDate = new DateTime(2026, 12, 17),
                Paused = true,
                MuteUntil = muteUntil
            });

            var loaded = store.Load();

            Assert.Equal(new DateTime(2026, 12, 17), loaded.MorningSummaryShownDate);
            Assert.True(loaded.Paused);
            Assert.Equal(muteUntil, loaded.MuteUntil);
        }
        finally
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void CorruptFile_ReturnsDefaultState()
    {
        var dir = Path.Combine(Path.GetTempPath(), "notifier-state-tests", Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "state.json");
            File.WriteAllText(path, "{ pokvareno");

            Assert.Null(new AppStateStore(path).Load().MorningSummaryShownDate);
        }
        finally
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
    }
}
