namespace Notifier.MockApi;

public enum ReplaceResult
{
    Ok,
    ItemNotFound,
    ItemAlreadyExists,
    InvalidArguments
}

public sealed record LicenceSnapshot(bool Available, IReadOnlyList<long> ItemIds, string TargetUrl);

/// <summary>
/// Stanje mock servisa za Licence endpoint, u memoriji i thread-safe.
/// </summary>
public sealed class LicenceState
{
    public const string DefaultTargetUrl = "http://localhost:5170/licence";

    private readonly object _sync = new();
    private List<long> _itemIds = new() { 301 };
    private string _targetUrl = DefaultTargetUrl;
    private bool _available = true;

    public void Reset()
    {
        lock (_sync)
        {
            _itemIds = new List<long> { 301 };
            _targetUrl = DefaultTargetUrl;
            _available = true;
        }
    }

    public LicenceSnapshot Get()
    {
        lock (_sync)
            return new LicenceSnapshot(_available, _itemIds.ToArray(), _targetUrl);
    }

    /// <summary>
    /// Dodaje sledeći novi ID (max + 1, ili 301 ako je lista prazna) i vraća ga.
    /// </summary>
    public long AddNextItem()
    {
        lock (_sync)
        {
            var next = _itemIds.Count == 0 ? 301 : _itemIds.Max() + 1;
            _itemIds.Add(next);
            return next;
        }
    }

    public void Set(IEnumerable<long>? itemIds, string? targetUrl)
    {
        lock (_sync)
        {
            if (itemIds is not null)
                _itemIds = itemIds.Distinct().ToList();

            if (targetUrl is not null)
                _targetUrl = targetUrl;
        }
    }

    public ReplaceResult Replace(long remove, long add)
    {
        if (remove == add)
            return ReplaceResult.InvalidArguments;

        lock (_sync)
        {
            if (!_itemIds.Contains(remove))
                return ReplaceResult.ItemNotFound;

            if (_itemIds.Contains(add))
                return ReplaceResult.ItemAlreadyExists;

            _itemIds.Remove(remove);
            _itemIds.Add(add);
            return ReplaceResult.Ok;
        }
    }

    public void SetAvailability(bool available)
    {
        lock (_sync)
            _available = available;
    }
}
