namespace Qubell.Infrastructure.Integrations.WebPush;

public sealed record WebPushSendOptions(int TtlSeconds, string Topic);
