namespace Qubell.Infrastructure.Integrations.WebPush.Abstractions;

public interface IWebPushSender
{
    Task<WebPushSendResult> SendAsync(WebPushTarget target, string payloadJson, WebPushSendOptions options, CancellationToken ct);
}
