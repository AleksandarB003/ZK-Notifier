using System.Globalization;

namespace Notifier.Licence.Logic;

/// <summary>
/// Parsiranje i validacija unosa iz dijaloga, izdvojeno iz UI koda da bi bilo testabilno.
/// </summary>
public static class InputValidation
{
    public const int MaxMuteDays = 365;
    public const int MaxScheduleSeconds = 24 * 60 * 60;
    public const int MaxTestNotifications = 50;

    public static bool TryParseNonNegative(string? text, out int value)
    {
        var trimmed = text?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            value = 0;
            return true;
        }

        return int.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }

    public static bool TryParseInterval(
        string? hoursText,
        string? minutesText,
        string? secondsText,
        out int totalSeconds,
        out string? error)
    {
        totalSeconds = 0;
        error = null;

        if (!TryParseNonNegative(hoursText, out var hours) ||
            !TryParseNonNegative(minutesText, out var minutes) ||
            !TryParseNonNegative(secondsText, out var seconds))
        {
            error = "Sati, minuta i sekundi moraju biti nenegativni celi brojevi.";
            return false;
        }

        if (minutes > 59 || seconds > 59)
        {
            error = "Minuta i sekundi moraju biti između 0 i 59.";
            return false;
        }

        if (hours > 24)
        {
            error = "Sati mogu biti najviše 24.";
            return false;
        }

        var interval = hours * 3600 + minutes * 60 + seconds;
        if (interval < Settings.SettingsStore.MinIntervalSeconds || interval > Settings.SettingsStore.MaxIntervalSeconds)
        {
            error = $"Interval mora biti između {Settings.SettingsStore.MinIntervalSeconds} sekundi i 24 sata.";
            return false;
        }

        totalSeconds = interval;
        return true;
    }

    public static bool TryParseMuteDuration(
        string? daysText,
        string? hoursText,
        string? minutesText,
        out TimeSpan duration,
        out string? error)
    {
        duration = TimeSpan.Zero;
        error = null;

        if (!TryParseNonNegative(daysText, out var days) ||
            !TryParseNonNegative(hoursText, out var hours) ||
            !TryParseNonNegative(minutesText, out var minutes))
        {
            error = "Dani, sati i minuti moraju biti nenegativni celi brojevi.";
            return false;
        }

        if (hours > 23 || minutes > 59)
        {
            error = "Sati moraju biti između 0 i 23, a minuti između 0 i 59.";
            return false;
        }

        if (days > MaxMuteDays)
        {
            error = $"Maksimalno trajanje je {MaxMuteDays} dana.";
            return false;
        }

        var result = new TimeSpan(days, hours, minutes, 0);
        if (result <= TimeSpan.Zero)
        {
            error = "Trajanje mora biti veće od 0.";
            return false;
        }

        if (result > TimeSpan.FromDays(MaxMuteDays))
        {
            error = $"Maksimalno trajanje je {MaxMuteDays} dana.";
            return false;
        }

        duration = result;
        return true;
    }

    public static bool TryParseScheduleDelay(
        string? minutesText,
        string? secondsText,
        out TimeSpan delay,
        out string? error)
    {
        delay = TimeSpan.Zero;
        error = null;

        if (!TryParseNonNegative(minutesText, out var minutes) ||
            !TryParseNonNegative(secondsText, out var seconds))
        {
            error = "Minuta i sekundi moraju biti nenegativni celi brojevi.";
            return false;
        }

        if (seconds > 59)
        {
            error = "Sekundi mogu biti između 0 i 59.";
            return false;
        }

        if (minutes > MaxScheduleSeconds / 60)
        {
            error = "Vreme mora biti između 1 sekunde i 24 sata.";
            return false;
        }

        var totalSeconds = minutes * 60 + seconds;
        if (totalSeconds <= 0 || totalSeconds > MaxScheduleSeconds)
        {
            error = "Vreme mora biti između 1 sekunde i 24 sata.";
            return false;
        }

        delay = TimeSpan.FromSeconds(totalSeconds);
        return true;
    }

    public static bool TryParseNotificationCount(string? text, out int count, out string? error)
    {
        count = 0;
        error = null;

        if (!int.TryParse(text?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var value) ||
            value < 1 ||
            value > MaxTestNotifications)
        {
            error = $"Broj notifikacija mora biti između 1 i {MaxTestNotifications}.";
            return false;
        }

        count = value;
        return true;
    }

    public static bool TryParseQuietHours(
        string? startText,
        string? endText,
        out int startMinutes,
        out int endMinutes,
        out string? error)
    {
        startMinutes = 0;
        endMinutes = 0;
        error = null;

        if (!TryParseTimeOfDay(startText, out startMinutes) ||
            !TryParseTimeOfDay(endText, out endMinutes))
        {
            error = "Quiet hours vreme mora biti u formatu HH:mm (npr. 22:00).";
            return false;
        }

        if (startMinutes == endMinutes)
        {
            error = "Početak i kraj quiet hours ne mogu biti isto vreme.";
            return false;
        }

        return true;
    }

    private static bool TryParseTimeOfDay(string? text, out int minutes)
    {
        minutes = 0;
        var parts = (text ?? string.Empty).Trim().Split(':');
        if (parts.Length != 2 ||
            !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var hour) ||
            !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var minute) ||
            hour is < 0 or > 23 ||
            minute is < 0 or > 59)
        {
            return false;
        }

        minutes = hour * 60 + minute;
        return true;
    }
}
