using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Qubell.Application.Options;
using Qubell.Application.Services;
using Qubell.Infrastructure.Repositories.Abstractions;
using Xunit;

namespace Qubell.UnitTests.Workers;

public sealed class CleanupServiceTests
{
    [Fact]
    public async Task Run_deletes_retention_targets_with_time_provider()
    {
        var ct = TestContext.Current.CancellationToken;
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 11, 4, 12, 0, 0, TimeSpan.Zero));
        var cleanup = Substitute.For<ICleanupRepository>();
        var options = Options.Create(new CleanupOptions
        {
            PushDeliveryRetention = TimeSpan.FromDays(7),
            ProcessedOutboxRetention = TimeSpan.FromDays(7),
            ThrottleRetention = TimeSpan.FromDays(1),
        });
        var service = new CleanupService(cleanup, options, clock);

        await service.RunAsync(ct);

        var now = clock.GetUtcNow();
        await cleanup.Received(1).DeleteOldPushDeliveriesAsync(now.AddDays(-7), ct);
        await cleanup.Received(1).DeleteExpiredSubscriptionsAsync(now, ct);
        await cleanup.Received(1).DeleteExpiredGuestLinksAsync(now, ct);
        await cleanup.Received(1).DeleteExpiredSessionsAsync(now, ct);
        await cleanup.Received(1).DeleteOldThrottlesAsync(now.AddDays(-1), ct);
        await cleanup.Received(1).DeleteProcessedOutboxAsync(now.AddDays(-7), ct);
    }
}
