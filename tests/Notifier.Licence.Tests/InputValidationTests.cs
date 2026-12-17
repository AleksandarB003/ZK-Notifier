using Notifier.Licence.Logic;

namespace Notifier.Licence.Tests;

public class InputValidationTests
{
    [Theory]
    [InlineData("0", 0)]
    [InlineData(" 30 ", 30)]
    [InlineData("", 0)]
    public void TryParseNonNegative_AcceptsNonNegativeNumbersAndEmpty(string? text, int expected)
    {
        Assert.True(InputValidation.TryParseNonNegative(text, out var value));
        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("1.5")]
    [InlineData("abc")]
    public void TryParseNonNegative_RejectsInvalidValues(string text)
    {
        Assert.False(InputValidation.TryParseNonNegative(text, out _));
    }

    [Theory]
    [InlineData("0", "0", "5", 5)]
    [InlineData("0", "1", "0", 60)]
    [InlineData("1", "0", "0", 3600)]
    [InlineData("24", "0", "0", 86400)]
    public void TryParseInterval_AcceptsValidRange(
        string hours,
        string minutes,
        string seconds,
        int expected)
    {
        Assert.True(InputValidation.TryParseInterval(hours, minutes, seconds, out var value, out var error));
        Assert.Null(error);
        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData("-1", "0", "0")]
    [InlineData("0", "60", "0")]
    [InlineData("0", "0", "60")]
    [InlineData("25", "0", "0")]
    [InlineData("0", "0", "4")]
    [InlineData("24", "0", "1")]
    public void TryParseInterval_RejectsInvalidRange(string hours, string minutes, string seconds)
    {
        Assert.False(InputValidation.TryParseInterval(hours, minutes, seconds, out _, out var error));
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Theory]
    [InlineData("0", "0", "1", 60)]
    [InlineData("1", "2", "3", 93780)]
    [InlineData("365", "0", "0", 365 * 86400)]
    public void TryParseMuteDuration_AcceptsValidRange(
        string days,
        string hours,
        string minutes,
        int expectedSeconds)
    {
        Assert.True(InputValidation.TryParseMuteDuration(days, hours, minutes, out var duration, out var error));
        Assert.Null(error);
        Assert.Equal(TimeSpan.FromSeconds(expectedSeconds), duration);
    }

    [Theory]
    [InlineData("0", "0", "0")]
    [InlineData("0", "24", "0")]
    [InlineData("0", "0", "60")]
    [InlineData("366", "0", "0")]
    [InlineData("-1", "0", "1")]
    public void TryParseMuteDuration_RejectsInvalidRange(string days, string hours, string minutes)
    {
        Assert.False(InputValidation.TryParseMuteDuration(days, hours, minutes, out _, out var error));
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Theory]
    [InlineData("0", "1", 1)]
    [InlineData("1", "30", 90)]
    [InlineData("1440", "0", 86400)]
    public void TryParseScheduleDelay_AcceptsValidRange(string minutes, string seconds, int expectedSeconds)
    {
        Assert.True(InputValidation.TryParseScheduleDelay(minutes, seconds, out var delay, out var error));
        Assert.Null(error);
        Assert.Equal(TimeSpan.FromSeconds(expectedSeconds), delay);
    }

    [Theory]
    [InlineData("0", "0")]
    [InlineData("0", "60")]
    [InlineData("1441", "0")]
    [InlineData("-1", "5")]
    public void TryParseScheduleDelay_RejectsInvalidRange(string minutes, string seconds)
    {
        Assert.False(InputValidation.TryParseScheduleDelay(minutes, seconds, out _, out var error));
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Theory]
    [InlineData("1", 1)]
    [InlineData("50", 50)]
    public void TryParseNotificationCount_AcceptsRange(string text, int expected)
    {
        Assert.True(InputValidation.TryParseNotificationCount(text, out var count, out var error));
        Assert.Null(error);
        Assert.Equal(expected, count);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("51")]
    [InlineData("-1")]
    [InlineData("abc")]
    public void TryParseNotificationCount_RejectsInvalid(string text)
    {
        Assert.False(InputValidation.TryParseNotificationCount(text, out _, out var error));
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Theory]
    [InlineData("22:00", "07:00", 22 * 60, 7 * 60)]
    [InlineData("8:05", "9:00", 8 * 60 + 5, 9 * 60)]
    [InlineData("00:00", "23:59", 0, 23 * 60 + 59)]
    public void TryParseQuietHours_AcceptsValidRange(
        string start,
        string end,
        int expectedStart,
        int expectedEnd)
    {
        Assert.True(InputValidation.TryParseQuietHours(start, end, out var startMinutes, out var endMinutes, out var error));
        Assert.Null(error);
        Assert.Equal(expectedStart, startMinutes);
        Assert.Equal(expectedEnd, endMinutes);
    }

    [Theory]
    [InlineData("22:00", "22:00")]
    [InlineData("24:00", "07:00")]
    [InlineData("22:60", "07:00")]
    [InlineData("2200", "07:00")]
    [InlineData("", "07:00")]
    public void TryParseQuietHours_RejectsInvalidRange(string start, string end)
    {
        Assert.False(InputValidation.TryParseQuietHours(start, end, out _, out _, out var error));
        Assert.False(string.IsNullOrWhiteSpace(error));
    }
}
