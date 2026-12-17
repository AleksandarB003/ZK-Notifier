using System.Globalization;

namespace Notifier.Licence.Logic;

/// <summary>
/// Quiet hours mogu da pređu ponoć (npr. 22:00–07:00).
/// </summary>
public static class QuietHoursPolicy
{
    public const int MinutesPerDay = 24 * 60;

    public static bool IsQuiet(TimeSpan timeOfDay, int startMinutes, int endMinutes)
    {
        if (timeOfDay < TimeSpan.Zero || timeOfDay >= TimeSpan.FromDays(1))
            throw new ArgumentOutOfRangeException(nameof(timeOfDay), timeOfDay, "Vreme mora biti unutar jednog dana.");
        if (startMinutes is < 0 or >= MinutesPerDay)
            throw new ArgumentOutOfRangeException(nameof(startMinutes), startMinutes, "Početak quiet hours mora biti između 0 i 1439 minuta.");
        if (endMinutes is < 0 or >= MinutesPerDay)
            throw new ArgumentOutOfRangeException(nameof(endMinutes), endMinutes, "Kraj quiet hours mora biti između 0 i 1439 minuta.");
        if (startMinutes == endMinutes)
            return false;

        var current = (int)timeOfDay.TotalMinutes;
        return startMinutes < endMinutes
            ? current >= startMinutes && current < endMinutes
            : current >= startMinutes || current < endMinutes;
    }

    public static string FormatRange(int startMinutes, int endMinutes)
    {
        return $"{FormatMinutes(startMinutes)}–{FormatMinutes(endMinutes)}";
    }

    public static string FormatMinutes(int minutes)
    {
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{minutes / 60:00}:{minutes % 60:00}");
    }
}
