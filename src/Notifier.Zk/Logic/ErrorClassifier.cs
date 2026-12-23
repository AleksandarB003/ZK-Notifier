using System.Net;
using System.Net.Http;
using Notifier.Zk.Api;
using Notifier.Zk.Models;

namespace Notifier.Zk.Logic;

public static class ErrorClassifier
{
    public static PollStatus Classify(Exception exception) => exception switch
    {
        HttpRequestException => PollStatus.ServerUnavailable,
        OperationCanceledException => PollStatus.ServerUnavailable,
        NotificationApiException api when IsTemporary(api.StatusCode) => PollStatus.ServerUnavailable,
        _ => PollStatus.Error
    };

    private static bool IsTemporary(HttpStatusCode code) =>
        (int)code >= 500
        || code == HttpStatusCode.RequestTimeout
        || code == HttpStatusCode.TooManyRequests;
}