namespace Notifier.Zk.Logic;

public sealed class DateRolloverWatcher
{
    private readonly Func<DateTimeOffset> _now;
    private DateTime? _lastDate;

    public DateRolloverWatcher(Func<DateTimeOffset> now)
    {
        _now = now ?? throw new ArgumentNullException(nameof(now));
    }

    public bool HasDateChanged()
    {
        var today = _now().Date;

        if (_lastDate is null)
        {
            _lastDate = today;
            return false;
        }

        if (_lastDate != today)
        {
            _lastDate = today;
            return true;
        }

        return false;
    }
}