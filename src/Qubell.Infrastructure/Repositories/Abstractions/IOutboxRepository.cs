using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;

namespace Qubell.Infrastructure.Repositories.Abstractions;

public sealed record OutboxLease(Guid OutboxId, int Attempts, Guid OrderId, Guid RestaurantId, Guid BranchId, long OrderRevision, OutboxTopic Topic, DateTimeOffset CreatedAt);

public sealed record OutboxOrderState(OrderStatus Status, long Revision, int Number, string RestaurantName, string RestaurantSlug, string? LogoHash);

public sealed record OutboxPushTarget(Guid SubscriptionId, Language Language, string Endpoint, string P256dh, string Auth, bool Usable);

public interface IOutboxRepository
{
    Task<OutboxLease?> ClaimNextAsync(DateTimeOffset now, TimeSpan lease, CancellationToken ct);

    Task<NotificationOutboxItem?> LockLeaseAsync(Guid outboxId, int attempt, CancellationToken ct);

    Task<OutboxOrderState?> GetOrderStateAsync(Guid restaurantId, Guid orderId, CancellationToken ct);

    Task<IReadOnlyList<OutboxPushTarget>> ListTargetsAsync(Guid restaurantId, Guid orderId, DateTimeOffset now, CancellationToken ct);

    Task<PushDelivery> GetOrAddDeliveryAsync(Guid outboxId, Guid subscriptionId, DateTimeOffset now, CancellationToken ct);

    Task SetQueuedDeliveriesAsync(Guid outboxId, DeliveryStatus status, DateTimeOffset now, CancellationToken ct);

    Task<bool> AnyQueuedDeliveriesAsync(Guid outboxId, CancellationToken ct);

    Task DeleteSubscriptionAsync(Guid restaurantId, Guid subscriptionId, CancellationToken ct);
}
