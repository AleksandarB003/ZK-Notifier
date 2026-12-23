namespace Notifier.MockApi;

public sealed record ZkTask(long Id, DateOnly DueDate);

public sealed record ZkSnapshot(bool Available, DateOnly Today, IReadOnlyList<long> ItemIds);

public sealed class ZkState
{
    private readonly object _sync = new();
    private readonly Func<DateTimeOffset> _clock;
    private readonly List<ZkTask> _tasks = new();
    private int _dayOffset;
    private bool _available;

    public ZkState(Func<DateTimeOffset> clock)
    {
        _clock = clock;
        Reset();
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock().DateTime).AddDays(_dayOffset);

    public void Reset()
    {
        lock (_sync)
        {
            _dayOffset = 0;
            _available = true;
            _tasks.Clear();

            _tasks.AddRange(new[]
            {
                new ZkTask(101, Today),
                new ZkTask(102, Today),
                new ZkTask(103, Today),
                new ZkTask(104, Today.AddDays(1)),
                new ZkTask(105, Today.AddDays(1))
            });
        }
    }

    public ZkSnapshot Get()
    {
        lock (_sync)
        {
            var today = Today;
            var ids = _tasks.Where(t => t.DueDate == today).Select(t => t.Id).ToArray();
            return new ZkSnapshot(_available, today, ids);
        }
    }

    public long AddTaskForToday()
    {
        lock (_sync)
        {
            var id = _tasks.Count == 0 ? 101 : _tasks.Max(t => t.Id) + 1;
            _tasks.Add(new ZkTask(id, Today));
            return id;
        }
    }

    public bool Remove(long id)
    {
        lock (_sync)
            return _tasks.RemoveAll(t => t.Id == id) > 0;
    }

    public void NextDay()
    {
        lock (_sync)
            _dayOffset++;
    }

    public void SetAvailability(bool available)
    {
        lock (_sync)
            _available = available;
    }
}