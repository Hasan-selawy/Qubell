using System.Text.Json;
using Microsoft.Extensions.Options;
using Qubell.Application.Options;
using Qubell.Application.Services.Abstractions;
using Qubell.Infrastructure.Integrations.WebPush;
using Qubell.Infrastructure.Integrations.WebPush.Abstractions;
using Qubell.Infrastructure.Models.Enums;
using Qubell.Infrastructure.Repositories.Abstractions;
using Qubell.Infrastructure.UnitOfWork.Abstractions;
using Qubell.Shared.Resources;
using Language = Qubell.Infrastructure.Models.Enums.Language;

namespace Qubell.Application.Services;

public sealed class OutboxDispatchService(
    IOutboxRepository outbox,
    IWebPushSender pushSender,
    IUnitOfWork uow,
    IOptions<AppOptions> app,
    IOptions<PushOptions> push,
    TimeProvider clock) : IOutboxDispatchService
{
    public async Task<int> ProcessDueAsync(int maxItems, CancellationToken ct)
    {
        if (!push.Value.IsConfigured)
        {
            return 0;
        }

        var processed = 0;
        while (processed < maxItems)
        {
            OutboxLease? lease;
            await uow.BeginAsync(ct);
            try
            {
                lease = await outbox.ClaimNextAsync(clock.GetUtcNow(), NotificationPolicy.Lease, ct);
                await uow.CommitAsync(ct);
            }
            catch
            {
                await uow.RollbackAsync(ct);
                throw;
            }

            if (lease is null)
            {
                break;
            }

            await ProcessLeaseAsync(lease, ct);
            processed++;
        }

        return processed;
    }

    private async Task ProcessLeaseAsync(OutboxLease lease, CancellationToken ct)
    {
        if (await ExpireIfNeededAsync(lease, ct))
        {
            return;
        }

        var targets = await outbox.ListTargetsAsync(lease.RestaurantId, lease.OrderId, clock.GetUtcNow(), ct);
        foreach (var target in targets)
        {
            if (await ExpireIfNeededAsync(lease, ct))
            {
                return;
            }

            var shouldSend = await PrepareDeliveryAsync(lease, target, ct);
            if (!shouldSend)
            {
                continue;
            }

            var state = await outbox.GetOrderStateAsync(lease.RestaurantId, lease.OrderId, ct);
            if (state is null)
            {
                await ExpireLeaseAsync(lease, "Order missing", ct);
                return;
            }

            var payload = BuildPayload(lease, state, target);
            var outcome = await pushSender.SendAsync(
                new WebPushTarget(target.Endpoint, target.P256dh, target.Auth),
                payload.Json,
                new WebPushSendOptions(NotificationPolicy.PushTtlSeconds, payload.Topic),
                ct);

            await RecordOutcomeAsync(lease, target, outcome, ct);
        }

        await FinishAsync(lease, ct);
    }

    private async Task<bool> PrepareDeliveryAsync(OutboxLease lease, OutboxPushTarget target, CancellationToken ct)
    {
        await uow.BeginAsync(ct);
        try
        {
            var now = clock.GetUtcNow();
            if (await outbox.LockLeaseAsync(lease.OutboxId, lease.Attempts, ct) is null)
            {
                await uow.RollbackAsync(ct);
                return false;
            }

            if (!target.Usable)
            {
                var delivery = await outbox.GetOrAddDeliveryAsync(lease.OutboxId, target.SubscriptionId, now, ct);
                if (delivery.Status == DeliveryStatus.Queued)
                {
                    delivery.Status = DeliveryStatus.Expired;
                    delivery.UpdatedAt = now;
                }

                await uow.CommitAsync(ct);
                return false;
            }

            var existing = await outbox.GetOrAddDeliveryAsync(lease.OutboxId, target.SubscriptionId, now, ct);
            var send = existing.Status == DeliveryStatus.Queued;
            await uow.CommitAsync(ct);
            return send;
        }
        catch
        {
            await uow.RollbackAsync(ct);
            throw;
        }
    }

    private async Task RecordOutcomeAsync(OutboxLease lease, OutboxPushTarget target, WebPushSendResult outcome, CancellationToken ct)
    {
        await uow.BeginAsync(ct);
        try
        {
            var now = clock.GetUtcNow();
            if (await outbox.LockLeaseAsync(lease.OutboxId, lease.Attempts, ct) is null)
            {
                await uow.RollbackAsync(ct);
                return;
            }

            var delivery = await outbox.GetOrAddDeliveryAsync(lease.OutboxId, target.SubscriptionId, now, ct);
            delivery.Attempts++;
            delivery.PushStatusCode = outcome.HttpStatus;
            delivery.LastError = Truncate(outcome.Error);
            delivery.UpdatedAt = now;

            switch (outcome.Kind)
            {
                case WebPushOutcomeKind.Accepted:
                    delivery.Status = DeliveryStatus.Accepted;
                    break;
                case WebPushOutcomeKind.Retry:
                    delivery.Status = DeliveryStatus.Queued;
                    break;
                case WebPushOutcomeKind.Gone:
                    delivery.Status = DeliveryStatus.Failed;
                    await outbox.DeleteSubscriptionAsync(lease.RestaurantId, target.SubscriptionId, ct);
                    break;
                case WebPushOutcomeKind.Rejected:
                    delivery.Status = DeliveryStatus.Failed;
                    break;
            }

            await uow.CommitAsync(ct);
        }
        catch
        {
            await uow.RollbackAsync(ct);
            throw;
        }
    }

    private async Task FinishAsync(OutboxLease lease, CancellationToken ct)
    {
        await uow.BeginAsync(ct);
        try
        {
            var now = clock.GetUtcNow();
            var item = await outbox.LockLeaseAsync(lease.OutboxId, lease.Attempts, ct);
            if (item is null)
            {
                await uow.RollbackAsync(ct);
                return;
            }

            var state = await outbox.GetOrderStateAsync(lease.RestaurantId, lease.OrderId, ct);
            if (state?.Status != OrderStatus.Ready || state.Revision != lease.OrderRevision)
            {
                item.Status = OutboxStatus.Expired;
                item.ProcessedAt = now;
                item.LockedUntil = null;
                item.LastError = Truncate("Readiness cycle ended");
                await outbox.SetQueuedDeliveriesAsync(item.Id, DeliveryStatus.Expired, now, ct);
                await uow.CommitAsync(ct);
                return;
            }

            if (now - lease.CreatedAt > NotificationPolicy.StaleAfter)
            {
                item.Status = OutboxStatus.Expired;
                item.ProcessedAt = now;
                item.LockedUntil = null;
                item.LastError = Truncate("Notification is stale");
                await outbox.SetQueuedDeliveriesAsync(item.Id, DeliveryStatus.Expired, now, ct);
                await uow.CommitAsync(ct);
                return;
            }

            if (await outbox.AnyQueuedDeliveriesAsync(item.Id, ct))
            {
                if (item.Attempts >= NotificationPolicy.MaxAttempts)
                {
                    item.Status = OutboxStatus.Failed;
                    item.ProcessedAt = now;
                    item.LockedUntil = null;
                    item.LastError = Truncate("Max attempts reached");
                }
                else
                {
                    item.Status = OutboxStatus.Pending;
                    item.LockedUntil = null;
                    item.AvailableAt = now.Add(NotificationPolicy.RetryDelay(item.Attempts));
                    item.LastError = Truncate("Retrying queued deliveries");
                }

                await uow.CommitAsync(ct);
                return;
            }

            item.Status = OutboxStatus.Sent;
            item.ProcessedAt = now;
            item.LockedUntil = null;
            item.LastError = null;
            await uow.CommitAsync(ct);
        }
        catch
        {
            await uow.RollbackAsync(ct);
            throw;
        }
    }

    private async Task<bool> ExpireIfNeededAsync(OutboxLease lease, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var state = await outbox.GetOrderStateAsync(lease.RestaurantId, lease.OrderId, ct);
        if (state?.Status == OrderStatus.Ready && state.Revision == lease.OrderRevision && now - lease.CreatedAt <= NotificationPolicy.StaleAfter)
        {
            return false;
        }

        var reason = now - lease.CreatedAt > NotificationPolicy.StaleAfter ? "Notification is stale" : "Readiness cycle ended";
        await ExpireLeaseAsync(lease, reason, ct);
        return true;
    }

    private async Task ExpireLeaseAsync(OutboxLease lease, string reason, CancellationToken ct)
    {
        await uow.BeginAsync(ct);
        try
        {
            var now = clock.GetUtcNow();
            var item = await outbox.LockLeaseAsync(lease.OutboxId, lease.Attempts, ct);
            if (item is null)
            {
                await uow.RollbackAsync(ct);
                return;
            }

            item.Status = OutboxStatus.Expired;
            item.ProcessedAt = now;
            item.LockedUntil = null;
            item.LastError = Truncate(reason);
            await outbox.SetQueuedDeliveriesAsync(item.Id, DeliveryStatus.Expired, now, ct);
            await uow.CommitAsync(ct);
        }
        catch
        {
            await uow.RollbackAsync(ct);
            throw;
        }
    }

    private (string Json, string Topic) BuildPayload(OutboxLease lease, OutboxOrderState state, OutboxPushTarget target)
    {
        var language = target.Language == Language.Ar ? "ar" : "en";
        var title = state.RestaurantName;
        var body = PushTextLookup.OrderReadyBody(language, state.Number);
        var badge = $"https://{app.Value.RootDomain}/icons/badge-96.png";
        var icon = state.LogoHash is { } hash
            ? $"https://{state.RestaurantSlug}.{app.Value.RootDomain}/api/v1/public/logos/{lease.RestaurantId}/{hash}"
            : badge;
        var tag = lease.OrderId.ToString("N");
        var payload = new
        {
            v = 1,
            kind = "ORDER_READY",
            orderId = lease.OrderId,
            orderNumber = state.Number,
            locale = language,
            title,
            body,
            icon,
            badge,
            tag,
        };
        return (JsonSerializer.Serialize(payload), tag);
    }

    private static string? Truncate(string? value) =>
        value is null ? null : value.Length <= 500 ? value : value[..500];
}
