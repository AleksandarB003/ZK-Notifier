using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using Notifier.Zk.Models;

namespace Notifier.Zk.Api;

public sealed class NotificationApiClient
{
    public const int MaxResponseBytes = 1024 * 1024;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;
    private readonly string _endpointPath;

    public NotificationApiClient(HttpClient httpClient, string endpointPath)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _endpointPath = endpointPath ?? throw new ArgumentNullException(nameof(endpointPath));
    }

    public async Task<NotificationPayload> GetNotificationsAsync(
        string baseUrl,
        CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri))
            throw new ArgumentException("Adresa servisa nije validna.", nameof(baseUrl));

        var url = baseUri.ToString().TrimEnd('/') + _endpointPath;

        using var response = await _httpClient
            .GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            throw new NotificationApiException(
                response.StatusCode,
                $"Server je vratio {(int)response.StatusCode} {response.ReasonPhrase}.");
        }

        var json = await ReadBodyWithLimitAsync(response.Content, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(json))
            throw new JsonException("Server je vratio prazan odgovor.");

        var payload = JsonSerializer.Deserialize<NotificationPayload>(json, JsonOptions);

        if (payload?.ItemIds is null)
            throw new JsonException("Server je vratio neispravan JSON.");

        return payload;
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