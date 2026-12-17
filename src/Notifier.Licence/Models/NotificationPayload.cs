using System.Text.Json.Serialization;

namespace Notifier.Licence.Models;

/// <summary>
/// Odgovor sa GET /api/notifications/licence.
/// </summary>
public sealed record NotificationPayload
{
    [JsonPropertyName("count")]
    public int Count { get; init; }

    [JsonPropertyName("itemIds")]
    public IReadOnlyList<long> ItemIds { get; init; } = Array.Empty<long>();

    [JsonPropertyName("targetUrl")]
    public string TargetUrl { get; init; } = string.Empty;
}
