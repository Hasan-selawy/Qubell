using Microsoft.EntityFrameworkCore;
using Qubell.Infrastructure.Context;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;
using Qubell.Infrastructure.Repositories.Abstractions;

namespace Qubell.Infrastructure.Repositories;

public sealed class OutboxRepository(QubellDbContext db) : IOutboxRepository
{
    public async Task<OutboxLease?> ClaimNextAsync(DateTimeOffset now, TimeSpan lease, CancellationToken ct)
    {
        var lockedUntil = now.Add(lease);
        var ids = await db.Database.SqlQuery<Guid>($"""
            UPDATE notification_outbox AS n
            SET status = 'PROCESSING',
                locked_until = {lockedUntil},
                attempts = n.attempts + 1,
                updated_at = {now}
            WHERE n.id = (
                SELECT id FROM notification_outbox
                WHERE (status = 'PENDING' AND available_at <= {now})
                   OR (status = 'PROCESSING' AND (locked_until IS NULL OR locked_until < {now}))
                ORDER BY created_at
                FOR UPDATE SKIP LOCKED
                LIMIT 1
            )
            RETURNING id AS "Value"
            """).ToListAsync(ct);

        if (ids.Count == 0)
        {
            return null;
        }

        var claimed = await db.NotificationOutbox.IgnoreQueryFilters().SingleAsync(o => o.Id == ids[0], ct);
        return new OutboxLease(claimed.Id, claimed.Attempts, claimed.OrderId, claimed.RestaurantId, claimed.BranchId, claimed.OrderRevision, claimed.Topic, claimed.CreatedAt);
    }

    public async Task<NotificationOutboxItem?> LockLeaseAsync(Guid outboxId, int attempt, CancellationToken ct)
    {
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM notification_outbox WHERE id = {outboxId} FOR UPDATE", ct);
        var outbox = await db.NotificationOutbox.IgnoreQueryFilters().SingleOrDefaultAsync(o => o.Id == outboxId, ct);
        if (outbox is null || outbox.Status != OutboxStatus.Processing || outbox.Attempts != attempt)
        {
            return null;
        }

        return outbox;
    }

    public async Task<OutboxOrderState?> GetOrderStateAsync(Guid restaurantId, Guid orderId, CancellationToken ct)
    {
        var row = await (
            from o in db.Orders.IgnoreQueryFilters().AsNoTracking()
            join r in db.Restaurants.IgnoreQueryFilters().AsNoTracking() on o.RestaurantId equals r.Id
            join logo in db.RestaurantLogos.IgnoreQueryFilters().AsNoTracking() on r.Id equals logo.RestaurantId into logos
            from logo in logos.DefaultIfEmpty()
            where o.RestaurantId == restaurantId && o.Id == orderId
            select new { o.Status, o.Revision, o.Number, r.Name, r.Slug, Hash = logo == null ? null : logo.Sha256 })
            .SingleOrDefaultAsync(ct);

        if (row is null)
        {
            return null;
        }

        var hash = row.Hash is { Length: > 0 } bytes ? Convert.ToHexStringLower(bytes) : null;
        return new OutboxOrderState(row.Status, row.Revision, row.Number, row.Name, row.Slug, hash);
    }

    public async Task<IReadOnlyList<OutboxPushTarget>> ListTargetsAsync(Guid restaurantId, Guid orderId, DateTimeOffset now, CancellationToken ct)
    {
        var rows = await (
            from s in db.PushSubscriptions.IgnoreQueryFilters().AsNoTracking()
            join g in db.GuestLinks.IgnoreQueryFilters().AsNoTracking() on s.GuestLinkId equals g.Id
            where s.RestaurantId == restaurantId && s.OrderId == orderId
            orderby s.CreatedAt
            select new { s, g.ExpiresAt, g.RevokedAt })
            .ToListAsync(ct);

        return rows.Select(row =>
        {
            var usable = row.s.ExpiresAt > now && row.ExpiresAt > now && row.RevokedAt is null;
            return new OutboxPushTarget(row.s.Id, row.s.Language, row.s.Endpoint, row.s.P256dh, row.s.Auth, usable);
        }).ToList();
    }

    public async Task<PushDelivery> GetOrAddDeliveryAsync(Guid outboxId, Guid subscriptionId, DateTimeOffset now, CancellationToken ct)
    {
        var existing = await db.PushDeliveries.IgnoreQueryFilters().SingleOrDefaultAsync(d => d.OutboxId == outboxId && d.SubscriptionId == subscriptionId, ct);
        if (existing is not null)
        {
            return existing;
        }

        var delivery = new PushDelivery
        {
            OutboxId = outboxId,
            SubscriptionId = subscriptionId,
            Status = DeliveryStatus.Queued,
            CreatedAt = now,
            UpdatedAt = now,
        };
        db.PushDeliveries.Add(delivery);
        return delivery;
    }

    public async Task SetQueuedDeliveriesAsync(Guid outboxId, DeliveryStatus status, DateTimeOffset now, CancellationToken ct) =>
        await db.PushDeliveries.IgnoreQueryFilters()
            .Where(d => d.OutboxId == outboxId && d.Status == DeliveryStatus.Queued)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, status).SetProperty(d => d.UpdatedAt, now), ct);

    public Task<bool> AnyQueuedDeliveriesAsync(Guid outboxId, CancellationToken ct) =>
        db.PushDeliveries.IgnoreQueryFilters().AnyAsync(d => d.OutboxId == outboxId && d.Status == DeliveryStatus.Queued, ct);

    public async Task DeleteSubscriptionAsync(Guid restaurantId, Guid subscriptionId, CancellationToken ct) =>
        await db.PushSubscriptions.IgnoreQueryFilters().Where(s => s.RestaurantId == restaurantId && s.Id == subscriptionId).ExecuteDeleteAsync(ct);
}
