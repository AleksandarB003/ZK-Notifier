using System.Net.Http;
using System.Text.Json;
using Notifier.Licence.Models;

namespace Notifier.Licence.Api;

/// <summary>
/// Poziva GET /api/notifications/licence i deserijalizuje JSON u NotificationPayload.
/// </summary>
public sealed class NotificationApiClient
{
    public const string LicenceEndpointPath = "/api/notifications/licence";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;

    public NotificationApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    public async Task<NotificationPayload> GetLicenceNotificationsAsync(
        string baseUrl,
        CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri))
            throw new ArgumentException("Base URL nije validan.", nameof(baseUrl));

        var url = baseUri.ToString().TrimEnd('/') + LicenceEndpointPath;

        using var response = await _httpClient
            .GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            throw new NotificationApiException(
                response.StatusCode,
                $"Server je vratio {(int)response.StatusCode} {response.ReasonPhrase}.");
        }

        var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(json))
            throw new JsonException("Server je vratio prazan odgovor.");

        return JsonSerializer.Deserialize<NotificationPayload>(json, JsonOptions)
               ?? throw new JsonException("Server je vratio neispravan JSON.");
    }
}
