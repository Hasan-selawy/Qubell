namespace Qubell.Infrastructure.Integrations.WebPush;

public enum WebPushOutcomeKind
{
    Accepted,
    Gone,
    Retry,
    Rejected,
}

public sealed record WebPushSendResult(WebPushOutcomeKind Kind, int? HttpStatus, string? Error);
