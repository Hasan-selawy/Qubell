using Microsoft.EntityFrameworkCore;
using Qubell.Infrastructure.Context;
using Qubell.Infrastructure.Models.Enums;
using Qubell.Infrastructure.Repositories.Abstractions;

namespace Qubell.Infrastructure.Repositories;

public sealed class CleanupRepository(QubellDbContext db) : ICleanupRepository
{
    public async Task<int> DeleteOldPushDeliveriesAsync(DateTimeOffset cutoff, CancellationToken ct) =>
        await db.PushDeliveries.IgnoreQueryFilters().Where(d => d.CreatedAt < cutoff).ExecuteDeleteAsync(ct);

    public async Task<int> DeleteExpiredSubscriptionsAsync(DateTimeOffset now, CancellationToken ct) =>
        await db.PushSubscriptions.IgnoreQueryFilters().Where(s => s.ExpiresAt <= now).ExecuteDeleteAsync(ct);

    public async Task<int> DeleteExpiredGuestLinksAsync(DateTimeOffset now, CancellationToken ct) =>
        await db.GuestLinks.IgnoreQueryFilters().Where(l => l.ExpiresAt <= now || l.RevokedAt != null).ExecuteDeleteAsync(ct);

    public async Task<int> DeleteExpiredSessionsAsync(DateTimeOffset now, CancellationToken ct) =>
        await db.UserSessions.IgnoreQueryFilters().Where(s => s.ExpiresAt <= now || s.RevokedAt != null).ExecuteDeleteAsync(ct);

    public async Task<int> DeleteOldThrottlesAsync(DateTimeOffset cutoff, CancellationToken ct) =>
        await db.LoginThrottles.Where(t => t.WindowStartedAt < cutoff && (t.LockedUntil == null || t.LockedUntil < cutoff)).ExecuteDeleteAsync(ct);

    public async Task<int> DeleteProcessedOutboxAsync(DateTimeOffset cutoff, CancellationToken ct) =>
        await db.NotificationOutbox.IgnoreQueryFilters()
            .Where(i => i.ProcessedAt != null && i.ProcessedAt < cutoff
                && (i.Status == OutboxStatus.Sent || i.Status == OutboxStatus.Failed || i.Status == OutboxStatus.Expired))
            .ExecuteDeleteAsync(ct);
}
