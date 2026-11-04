namespace Qubell.Infrastructure.Integrations.WebPush;

public static class WebPushOutcomes
{
    public static WebPushSendResult Classify(int? status) => status switch
    {
        >= 200 and < 300 => new(WebPushOutcomeKind.Accepted, status, null),
        404 or 410 => new(WebPushOutcomeKind.Gone, status, "Subscription gone"),
        429 or >= 500 => new(WebPushOutcomeKind.Retry, status, "Transient push failure"),
        null => new(WebPushOutcomeKind.Retry, null, "Push transport error"),
        _ => new(WebPushOutcomeKind.Rejected, status, "Push rejected"),
    };
}
