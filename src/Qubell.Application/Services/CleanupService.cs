using Microsoft.Extensions.Options;
using Qubell.Application.Options;
using Qubell.Application.Services.Abstractions;
using Qubell.Infrastructure.Repositories.Abstractions;

namespace Qubell.Application.Services;

public sealed class CleanupService(
    ICleanupRepository cleanup,
    IOptions<CleanupOptions> options,
    TimeProvider clock) : ICleanupService
{
    public async Task RunAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var deliveryCutoff = now - options.Value.PushDeliveryRetention;
        var outboxCutoff = now - options.Value.ProcessedOutboxRetention;
        var throttleCutoff = now - options.Value.ThrottleRetention;

        await cleanup.DeleteOldPushDeliveriesAsync(deliveryCutoff, ct);
        await cleanup.DeleteExpiredSubscriptionsAsync(now, ct);
        await cleanup.DeleteExpiredGuestLinksAsync(now, ct);
        await cleanup.DeleteExpiredSessionsAsync(now, ct);
        await cleanup.DeleteOldThrottlesAsync(throttleCutoff, ct);
        await cleanup.DeleteProcessedOutboxAsync(outboxCutoff, ct);
    }
}
