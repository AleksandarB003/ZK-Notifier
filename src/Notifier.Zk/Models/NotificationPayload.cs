using System.Text.Json.Serialization;

namespace Notifier.Zk.Models;

public sealed record NotificationPayload
{
    [JsonPropertyName("count")]
    [JsonRequired]
    public int Count { get; init; }

    [JsonPropertyName("itemIds")]
    [JsonRequired]
    public IReadOnlyList<long> ItemIds { get; init; } = Array.Empty<long>();

    [JsonPropertyName("targetUrl")]
    public string TargetUrl { get; init; } = string.Empty;
}