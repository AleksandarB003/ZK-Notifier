using Notifier.Licence.Logic;

namespace Notifier.Licence.Tests;

public class MorningSummaryPolicyTests
{
    [Fact]
    public void BeforeEight_IsNotDue()
    {
        var policy = new MorningSummaryPolicy();
        var now = new DateTimeOffset(2026, 12, 17, 7, 59, 59, TimeSpan.FromHours(1));

        Assert.False(policy.IsAfterStart(now));
        Assert.False(policy.ShouldShow(now, muted: false));
    }

    [Fact]
    public void AfterEight_IsDueOncePerDay()
    {
        var policy = new MorningSummaryPolicy();
        var now = new DateTimeOffset(2026, 12, 17, 8, 0, 0, TimeSpan.FromHours(1));

        Assert.True(policy.ShouldShow(now, muted: false));

        policy.MarkShown(now);

        Assert.True(policy.IsShownOn(now));
        Assert.False(policy.ShouldShow(now.AddHours(1), muted: false));
        Assert.True(policy.ShouldShow(now.AddDays(1), muted: false));
    }

    [Fact]
    public void Muted_IsNotDue_AndDoesNotMarkDay()
    {
        var policy = new MorningSummaryPolicy();
        var now = new DateTimeOffset(2026, 12, 17, 9, 0, 0, TimeSpan.FromHours(1));

        Assert.False(policy.ShouldShow(now, muted: true));
        Assert.False(policy.IsShownOn(now));
        Assert.True(policy.ShouldShow(now.AddMinutes(30), muted: false));
    }

    [Fact]
    public void PersistedShownDate_PreventsRepeatAfterRestart_NextDayAllowsAgain()
    {
        var firstStart = new DateTimeOffset(2026, 12, 17, 9, 0, 0, TimeSpan.FromHours(1));
        var first = new MorningSummaryPolicy();
        first.MarkShown(firstStart);
        var savedDate = first.ShownDate;

        var restarted = new MorningSummaryPolicy(shownDate: savedDate);
        var sameDayLater = new DateTimeOffset(2026, 12, 17, 17, 0, 0, TimeSpan.FromHours(1));
        var nextDay = new DateTimeOffset(2026, 12, 18, 8, 0, 0, TimeSpan.FromHours(1));

        Assert.False(restarted.ShouldShow(sameDayLater, muted: false));
        Assert.True(restarted.ShouldShow(nextDay, muted: false));
    }
}
