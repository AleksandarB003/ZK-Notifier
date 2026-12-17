namespace Notifier.Licence.Settings;

public sealed class AppSettings
{
    public string BaseUrl { get; set; } = "http://localhost:5170";
    public int IntervalSeconds { get; set; } = 60;
    public bool StartWithWindows { get; set; } = true;
    public bool MorningSummaryEnabled { get; set; } = true;
    public bool NotificationsEnabled { get; set; } = true;
    public bool SoundEnabled { get; set; } = true;
    public bool QuietHoursEnabled { get; set; }
    public int QuietHoursStartMinutes { get; set; } = 22 * 60;
    public int QuietHoursEndMinutes { get; set; } = 7 * 60;
}
