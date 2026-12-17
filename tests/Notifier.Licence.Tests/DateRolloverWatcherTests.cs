using Notifier.Licence.Logic;

namespace Notifier.Licence.Tests;

public class DateRolloverWatcherTests
{
    [Fact]
    public void FirstCall_RecordsDate_AndReturnsFalse()
    {
        var now = new DateTimeOffset(2026, 12, 17, 23, 59, 0, TimeSpan.FromHours(1));
        var watcher = new DateRolloverWatcher(() => now);

        Assert.False(watcher.HasDateChanged());
    }

    [Fact]
    public void SameDay_ReturnsFalse()
    {
        var now = new DateTimeOffset(2026, 12, 17, 8, 0, 0, TimeSpan.FromHours(1));
        var watcher = new DateRolloverWatcher(() => now);
        watcher.HasDateChanged();

        now = new DateTimeOffset(2026, 12, 17, 23, 59, 59, TimeSpan.FromHours(1));

        Assert.False(watcher.HasDateChanged());
    }

    [Fact]
    public void NextDay_ReturnsTrueOnlyOnce()
    {
        var now = new DateTimeOffset(2026, 12, 17, 23, 59, 0, TimeSpan.FromHours(1));
        var watcher = new DateRolloverWatcher(() => now);
        watcher.HasDateChanged();

        now = new DateTimeOffset(2026, 12, 18, 0, 1, 0, TimeSpan.FromHours(1));

        Assert.True(watcher.HasDateChanged());
        Assert.False(watcher.HasDateChanged());
    }
}
