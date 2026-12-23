using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using Notifier.Zk.Api;

namespace Notifier.Zk.Tests;

public class NotificationApiClientTests
{
    private const string EndpointPath = "/api/notifications/zk";

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly string _body;

        public StubHandler(string body, HttpStatusCode status)
        {
            _body = body;
            _status = status;
        }

        public Uri? LastRequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequestUri = request.RequestUri;
            var content = new StringContent(_body, Encoding.UTF8, "application/json");
            return Task.FromResult(new HttpResponseMessage(_status) { Content = content });
        }
    }

    private static NotificationApiClient CreateClient(string body, HttpStatusCode status = HttpStatusCode.OK)
        => new(new HttpClient(new StubHandler(body, status)), EndpointPath);

    [Fact]
    public async Task ReadsPayload_AndBuildsUrl()
    {
        var handler = new StubHandler(
            """{"count":2,"itemIds":[101,102],"targetUrl":"http://localhost:5170/zk"}""",
            HttpStatusCode.OK);
        var client = new NotificationApiClient(new HttpClient(handler), EndpointPath);

        var payload = await client.GetNotificationsAsync("http://localhost:5170/");

        Assert.Equal(2, payload.Count);
        Assert.Equal(new long[] { 101, 102 }, payload.ItemIds);
        Assert.Equal("http://localhost:5170/zk", payload.TargetUrl);
        Assert.Equal("http://localhost:5170/api/notifications/zk", handler.LastRequestUri!.ToString());
    }

    [Fact]
    public async Task ErrorStatus_ThrowsApiException()
    {
        var client = CreateClient("{}", HttpStatusCode.ServiceUnavailable);

        var ex = await Assert.ThrowsAsync<NotificationApiException>(
            () => client.GetNotificationsAsync("http://localhost:5170"));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, ex.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ nije json")]
    [InlineData("{}")]
    [InlineData("""{"count":1,"itemIds":null}""")]
    public async Task BadBody_ThrowsJsonException(string body)
    {
        var client = CreateClient(body);

        await Assert.ThrowsAsync<JsonException>(
            () => client.GetNotificationsAsync("http://localhost:5170"));
    }

    [Fact]
    public async Task TooLargeResponse_IsRejected()
    {
        var client = CreateClient(new string('a', NotificationApiClient.MaxResponseBytes + 1));

        await Assert.ThrowsAsync<InvalidDataException>(
            () => client.GetNotificationsAsync("http://localhost:5170"));
    }
}