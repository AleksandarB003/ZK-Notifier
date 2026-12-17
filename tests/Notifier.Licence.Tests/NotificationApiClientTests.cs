using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using Notifier.Licence.Api;

namespace Notifier.Licence.Tests;

public class NotificationApiClientTests
{
    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;

        public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) => _respond = respond;

        public Uri? LastRequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequestUri = request.RequestUri;
            return Task.FromResult(_respond(request));
        }
    }

    private static HttpResponseMessage JsonResponse(string json, HttpStatusCode status = HttpStatusCode.OK)
        => new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    [Fact]
    public async Task GetNotifications_DeserializesPayload_AndBuildsUrl()
    {
        const string json = """
        {
          "count": 3,
          "itemIds": [101, 102, 103],
          "targetUrl": "https://example.com/licence"
        }
        """;
        var handler = new StubHandler(_ => JsonResponse(json));
        using var http = new HttpClient(handler);
        var client = new NotificationApiClient(http);

        var payload = await client.GetLicenceNotificationsAsync("http://localhost:5170/");

        Assert.Equal(3, payload.Count);
        Assert.Equal(new long[] { 101, 102, 103 }, payload.ItemIds);
        Assert.Equal("https://example.com/licence", payload.TargetUrl);
        Assert.Equal("http://localhost:5170/api/notifications/licence", handler.LastRequestUri!.ToString());
    }

    [Fact]
    public async Task NonSuccessStatus_ThrowsNotificationApiException()
    {
        var handler = new StubHandler(_ => JsonResponse("{\"error\":\"down\"}", HttpStatusCode.ServiceUnavailable));
        using var http = new HttpClient(handler);
        var client = new NotificationApiClient(http);

        var ex = await Assert.ThrowsAsync<NotificationApiException>(
            () => client.GetLicenceNotificationsAsync("http://localhost:5170"));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, ex.StatusCode);
    }

    [Fact]
    public async Task InvalidJson_ThrowsJsonException()
    {
        var handler = new StubHandler(_ => JsonResponse("{ nije json"));
        using var http = new HttpClient(handler);
        var client = new NotificationApiClient(http);

        await Assert.ThrowsAsync<JsonException>(
            () => client.GetLicenceNotificationsAsync("http://localhost:5170"));
    }

    [Fact]
    public async Task EmptyBody_ThrowsJsonException()
    {
        var handler = new StubHandler(_ => JsonResponse(""));
        using var http = new HttpClient(handler);
        var client = new NotificationApiClient(http);

        await Assert.ThrowsAsync<JsonException>(
            () => client.GetLicenceNotificationsAsync("http://localhost:5170"));
    }

    [Fact]
    public async Task OversizedResponse_IsRejected()
    {
        var bigJson = "{\"count\":1,\"itemIds\":[1],\"targetUrl\":\"" + new string('a', NotificationApiClient.MaxResponseBytes + 100) + "\"}";
        var handler = new StubHandler(_ => JsonResponse(bigJson));
        using var http = new HttpClient(handler);
        var client = new NotificationApiClient(http);

        await Assert.ThrowsAsync<InvalidDataException>(
            () => client.GetLicenceNotificationsAsync("http://localhost:5170"));
    }
}
