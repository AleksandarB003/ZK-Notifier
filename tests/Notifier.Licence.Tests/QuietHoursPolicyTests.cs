using Notifier.Licence.Logic;

namespace Notifier.Licence.Tests;

public class QuietHoursPolicyTests
{
    [Theory]
    [InlineData(22, 0, true)]
    [InlineData(23, 59, true)]
    [InlineData(0, 0, true)]
    [InlineData(6, 59, true)]
    [InlineData(7, 0, false)]
    [InlineData(12, 0, false)]
    [InlineData(21, 59, false)]
    public void OvernightRange_CrossesMidnight(int hour, int minute, bool expected)
    {
        Assert.Equal(
            expected,
            QuietHoursPolicy.IsQuiet(new TimeSpan(hour, minute, 0), 22 * 60, 7 * 60));
    }

    [Theory]
    [InlineData(8, 59, false)]
    [InlineData(9, 0, true)]
    [InlineData(12, 30, true)]
    [InlineData(17, 0, false)]
    public void SameDayRange_RespectsBoundaries(int hour, int minute, bool expected)
    {
        Assert.Equal(
            expected,
            QuietHoursPolicy.IsQuiet(new TimeSpan(hour, minute, 0), 9 * 60, 17 * 60));
    }

    [Fact]
    public void EqualStartAndEnd_IsNeverQuiet()
    {
        Assert.False(QuietHoursPolicy.IsQuiet(new TimeSpan(12, 0, 0), 600, 600));
    }

    [Fact]
    public void InvalidArguments_AreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => QuietHoursPolicy.IsQuiet(TimeSpan.FromHours(24), 600, 1200));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => QuietHoursPolicy.IsQuiet(TimeSpan.FromHours(1), -1, 1200));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => QuietHoursPolicy.IsQuiet(TimeSpan.FromHours(1), 600, 1440));
    }

    [Fact]
    public void FormatRange_UsesHoursAndMinutes()
    {
        Assert.Equal("22:00–07:00", QuietHoursPolicy.FormatRange(22 * 60, 7 * 60));
        Assert.Equal("08:05", QuietHoursPolicy.FormatMinutes(8 * 60 + 5));
    }
}
