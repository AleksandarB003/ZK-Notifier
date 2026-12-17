using Notifier.Licence.Logic;

namespace Notifier.Licence.Tests;

public class ChangeDetectorTests
{
    [Fact]
    public void FirstCheck_IsBaseline_AndReportsNothing()
    {
        var detector = new ChangeDetector();

        var newIds = detector.Process(new long[] { 101, 102, 103 });

        Assert.Empty(newIds);
        Assert.True(detector.HasBaseline);
    }

    [Fact]
    public void SameCount_WithReplacedItem_ReportsOnlyNewItem()
    {
        var detector = new ChangeDetector();
        detector.Process(new long[] { 101, 102, 103 });

        var newIds = detector.Process(new long[] { 102, 103, 104 });

        Assert.Equal(new long[] { 104 }, newIds);
    }

    [Fact]
    public void SamePayload_DoesNotReportAgain()
    {
        var detector = new ChangeDetector();
        detector.Process(new long[] { 1, 2 });

        Assert.Empty(detector.Process(new long[] { 1, 2 }));
    }

    [Fact]
    public void RemovedItems_AreNotReported()
    {
        var detector = new ChangeDetector();
        detector.Process(new long[] { 1, 2, 3 });

        Assert.Empty(detector.Process(new long[] { 2, 3 }));
    }

    [Fact]
    public void DuplicateIds_AreReportedOnce()
    {
        var detector = new ChangeDetector();
        detector.Process(new long[] { 1 });

        var newIds = detector.Process(new long[] { 1, 2, 2, 3, 3 });

        Assert.Equal(new long[] { 2, 3 }, newIds);
    }

    [Fact]
    public void EmptyToNonEmpty_ReportsAllItems()
    {
        var detector = new ChangeDetector();
        detector.Process(Array.Empty<long>());

        Assert.Equal(new long[] { 5, 6 }, detector.Process(new long[] { 5, 6 }));
    }

    [Fact]
    public void Reset_MakesNextCheckBaseline()
    {
        var detector = new ChangeDetector();
        detector.Process(new long[] { 1, 2 });

        detector.Reset();

        Assert.Empty(detector.Process(new long[] { 2, 3 }));
        Assert.True(detector.HasBaseline);
    }
}
