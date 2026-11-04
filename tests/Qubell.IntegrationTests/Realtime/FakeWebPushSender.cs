using System.Collections.Concurrent;
using Qubell.Infrastructure.Integrations.WebPush;
using Qubell.Infrastructure.Integrations.WebPush.Abstractions;

namespace Qubell.IntegrationTests.Realtime;

public sealed class FakeWebPushSender : IWebPushSender
{
    private readonly ConcurrentQueue<WebPushCall> _calls = new();
    private Func<WebPushTarget, WebPushSendResult>? _handler;

    public IReadOnlyList<WebPushCall> Calls => _calls.ToArray();

    public void SetHandler(Func<WebPushTarget, WebPushSendResult> handler) => _handler = handler;

    public Task<WebPushSendResult> SendAsync(WebPushTarget target, string payloadJson, WebPushSendOptions options, CancellationToken ct)
    {
        _calls.Enqueue(new WebPushCall(target.Endpoint, payloadJson, options.Topic));
        var result = _handler?.Invoke(target) ?? WebPushOutcomes.Classify(201);
        return Task.FromResult(result);
    }
}

public sealed record WebPushCall(string Endpoint, string PayloadJson, string Topic);
