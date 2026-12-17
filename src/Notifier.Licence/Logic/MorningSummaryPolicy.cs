namespace Notifier.Licence.Logic;

/// <summary>
/// Odlučuje da li treba prikazati jutarnji pregled (najviše jednom dnevno,
/// na prvoj uspešnoj proveri posle zadatog vremena, osim kada je utišano).
/// </summary>
public sealed class MorningSummaryPolicy
{
    private readonly TimeSpan _start;
    private DateTime? _shownDate;

    public MorningSummaryPolicy(TimeSpan? start = null, DateTime? shownDate = null)
    {
        _start = start ?? new TimeSpan(8, 0, 0);
        _shownDate = shownDate?.Date;
    }

    public DateTime? ShownDate => _shownDate;

    public bool IsAfterStart(DateTimeOffset now) => now.TimeOfDay >= _start;

    public bool IsShownOn(DateTimeOffset now) => _shownDate == now.Date;

    public void MarkShown(DateTimeOffset now) => _shownDate = now.Date;

    public bool ShouldShow(DateTimeOffset now, bool muted)
        => !muted && IsAfterStart(now) && !IsShownOn(now);
}
