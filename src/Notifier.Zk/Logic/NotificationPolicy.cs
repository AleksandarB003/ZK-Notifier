namespace Notifier.Zk.Logic;

public enum NotificationKind
{
    None,
    NewItems,
    DailySummary
}

public sealed record NotificationDecision(NotificationKind Kind, int Count);

public sealed class NotificationPolicy
{
    private static readonly NotificationDecision Silent = new(NotificationKind.None, 0);

    private readonly ChangeDetector _detector = new();
    private readonly DateRolloverWatcher _dateWatcher;

    public NotificationPolicy(Func<DateTimeOffset> now)
    {
        _dateWatcher = new DateRolloverWatcher(now);

        _dateWatcher.HasDateChanged();
    }

    public NotificationDecision Evaluate(int count, IReadOnlyList<long> itemIds)
    {
        if (_dateWatcher.HasDateChanged())
        {
            _detector.Reset();
            _detector.Process(itemIds);

            return count > 0
                ? new NotificationDecision(NotificationKind.DailySummary, count)
                : Silent;
        }

        var newIds = _detector.Process(itemIds);

        return newIds.Count > 0
            ? new NotificationDecision(NotificationKind.NewItems, newIds.Count)
            : Silent;
    }
}