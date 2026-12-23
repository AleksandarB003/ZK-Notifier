using System.Net;
using System.Net.Http;
using System.Text.Json;
using Notifier.Zk.Api;
using Notifier.Zk.Logic;
using Notifier.Zk.Models;

namespace Notifier.Zk.Tests;

public class ErrorClassifierTests
{
    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, PollStatus.ServerUnavailable)]
    [InlineData(HttpStatusCode.ServiceUnavailable, PollStatus.ServerUnavailable)]
    [InlineData(HttpStatusCode.RequestTimeout, PollStatus.ServerUnavailable)]
    [InlineData(HttpStatusCode.TooManyRequests, PollStatus.ServerUnavailable)]
    [InlineData(HttpStatusCode.BadRequest, PollStatus.Error)]
    [InlineData(HttpStatusCode.Unauthorized, PollStatus.Error)]
    [InlineData(HttpStatusCode.NotFound, PollStatus.Error)]
    public void ApiError_IsClassifiedByStatusCode(HttpStatusCode code, PollStatus expected)
    {
        var exception = new NotificationApiException(code, "greška");

        Assert.Equal(expected, ErrorClassifier.Classify(exception));
    }

    [Fact]
    public void NetworkError_IsServerUnavailable() =>
        Assert.Equal(PollStatus.ServerUnavailable, ErrorClassifier.Classify(new HttpRequestException()));

    [Fact]
    public void Timeout_IsServerUnavailable() =>
        Assert.Equal(PollStatus.ServerUnavailable, ErrorClassifier.Classify(new TaskCanceledException()));

    [Fact]
    public void BadJson_IsError() =>
        Assert.Equal(PollStatus.Error, ErrorClassifier.Classify(new JsonException()));
}