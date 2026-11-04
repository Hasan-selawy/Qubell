namespace Qubell.Infrastructure.Repositories.Abstractions;

public interface ICleanupRepository
{
    Task<int> DeleteOldPushDeliveriesAsync(DateTimeOffset cutoff, CancellationToken ct);

    Task<int> DeleteExpiredSubscriptionsAsync(DateTimeOffset now, CancellationToken ct);

    Task<int> DeleteExpiredGuestLinksAsync(DateTimeOffset now, CancellationToken ct);

    Task<int> DeleteExpiredSessionsAsync(DateTimeOffset now, CancellationToken ct);

    Task<int> DeleteOldThrottlesAsync(DateTimeOffset cutoff, CancellationToken ct);

    Task<int> DeleteProcessedOutboxAsync(DateTimeOffset cutoff, CancellationToken ct);
}
