namespace Notifier.Licence.Models;

public enum PollStatus
{
    Ok,
    ServerUnavailable,
    Error
}

/// <summary>
/// Rezultat jedne provere Licence servisa.
/// </summary>
public sealed record PollResult
{
    public PollStatus Status { get; init; }
    public int Count { get; init; }
    public IReadOnlyList<long> NewItemIds { get; init; } = Array.Empty<long>();
    public string TargetUrl { get; init; } = string.Empty;
    public DateTimeOffset CheckedAt { get; init; }
    public string? ErrorMessage { get; init; }

    public bool IsSuccess => Status == PollStatus.Ok;
    public int NewCount => NewItemIds.Count;
}
