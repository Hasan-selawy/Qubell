namespace Qubell.Infrastructure.Integrations.WebPush;

public sealed record WebPushTarget(string Endpoint, string P256dh, string Auth);
