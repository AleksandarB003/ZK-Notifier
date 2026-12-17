using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using Notifier.Licence.Models;

namespace Notifier.Licence.Api;

/// <summary>
/// Poziva GET /api/notifications/licence i deserijalizuje JSON u NotificationPayload.
/// Odgovor je ograničen na 1 MB da loš/zloban server ne bi mogao da zaguši aplikaciju.
/// </summary>
public sealed class NotificationApiClient
{
    public const string LicenceEndpointPath = "/api/notifications/licence";
    public const int MaxResponseBytes = 1024 * 1024;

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

        if (response.Content.Headers.ContentLength is > MaxResponseBytes)
            throw new InvalidDataException($"Odgovor je veći od {MaxResponseBytes} bajtova.");

        var json = await ReadBodyWithLimitAsync(response.Content, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(json))
            throw new JsonException("Server je vratio prazan odgovor.");

        return JsonSerializer.Deserialize<NotificationPayload>(json, JsonOptions)
               ?? throw new JsonException("Server je vratio neispravan JSON.");
    }

    private static async Task<string> ReadBodyWithLimitAsync(HttpContent content, CancellationToken cancellationToken)
    {
        await using var stream = await content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];

        while (true)
        {
            var read = await stream.ReadAsync(chunk, cancellationToken).ConfigureAwait(false);
            if (read == 0)
                break;

            if (buffer.Length + read > MaxResponseBytes)
                throw new InvalidDataException($"Odgovor je veći od {MaxResponseBytes} bajtova.");

            buffer.Write(chunk, 0, read);
        }

        return Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
    }
}
