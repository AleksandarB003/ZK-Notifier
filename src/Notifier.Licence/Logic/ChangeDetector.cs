namespace Notifier.Licence.Logic;

/// <summary>
/// Poredi itemIds izmedju dve provere i vraca samo nove ID-jeve.
/// Prva provera je baseline i ne prijavljuje nista.
/// </summary>
public sealed class ChangeDetector
{
    private HashSet<long> _previousIds = new();
    private bool _hasBaseline;

    public bool HasBaseline => _hasBaseline;

    public IReadOnlyList<long> Process(IEnumerable<long> currentIds)
    {
        ArgumentNullException.ThrowIfNull(currentIds);

        var current = new HashSet<long>(currentIds);

        if (!_hasBaseline)
        {
            _previousIds = current;
            _hasBaseline = true;
            return Array.Empty<long>();
        }

        var newIds = new List<long>();
        var seenNew = new HashSet<long>();
        foreach (var id in currentIds)
        {
            if (!_previousIds.Contains(id) && seenNew.Add(id))
                newIds.Add(id);
        }

        _previousIds = current;
        return newIds;
    }

    /// <summary>
    /// Zaboravlja prethodno stanje; sledeca provera postaje novi baseline.
    /// </summary>
    public void Reset()
    {
        _previousIds.Clear();
        _hasBaseline = false;
    }
}
