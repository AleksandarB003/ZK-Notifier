using Notifier.Zk.Logic;

namespace Notifier.Zk.Tests;

public class NotificationPolicyTests
{
    private DateTimeOffset _now = new(2026, 12, 17, 23, 0, 0, TimeSpan.FromHours(1));

    private NotificationPolicy CreatePolicy() => new(() => _now);

    private void GoToNextMorning() =>
        _now = new DateTimeOffset(2026, 12, 18, 8, 0, 0, TimeSpan.FromHours(1));

    [Fact]
    public void FirstCheck_AtStartup_IsSilent()
    {
        var policy = CreatePolicy();

        var decision = policy.Evaluate(2, new long[] { 101, 102 });

        Assert.Equal(NotificationKind.None, decision.Kind);
    }

    [Fact]
    public void SameDay_NewItem_IsReported()
    {
        var policy = CreatePolicy();
        policy.Evaluate(2, new long[] { 101, 102 });

        var decision = policy.Evaluate(2, new long[] { 102, 103 });

        Assert.Equal(new NotificationDecision(NotificationKind.NewItems, 1), decision);
    }

    [Fact]
    public void NewDay_WithTasks_ReportsOneSummary()
    {
        var policy = CreatePolicy();
        policy.Evaluate(1, new long[] { 101 });
        GoToNextMorning();

        var decision = policy.Evaluate(2, new long[] { 104, 105 });

        Assert.Equal(new NotificationDecision(NotificationKind.DailySummary, 2), decision);
    }

    [Fact]
    public void NewDay_WithoutTasks_IsSilent()
    {
        var policy = CreatePolicy();
        policy.Evaluate(1, new long[] { 101 });
        GoToNextMorning();

        var decision = policy.Evaluate(0, Array.Empty<long>());

        Assert.Equal(NotificationKind.None, decision.Kind);
    }

    [Fact]
    public void AfterSummary_OnlyNewItemIsReported()
    {
        var policy = CreatePolicy();
        GoToNextMorning();
        policy.Evaluate(1, new long[] { 104 });

        var decision = policy.Evaluate(2, new long[] { 104, 105 });

        Assert.Equal(new NotificationDecision(NotificationKind.NewItems, 1), decision);
    }

    [Fact]
    public void NoResponseBeforeMidnight_StillReportsSummary()
    {
        var policy = CreatePolicy();
        GoToNextMorning();

        var decision = policy.Evaluate(1, new long[] { 104 });

        Assert.Equal(new NotificationDecision(NotificationKind.DailySummary, 1), decision);
    }
}