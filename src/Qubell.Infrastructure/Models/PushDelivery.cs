using Qubell.Infrastructure.Models.Enums;

namespace Qubell.Infrastructure.Models;

public sealed class PushDelivery
{
    public long Id { get; set; }

    public Guid OutboxId { get; set; }

    public NotificationOutboxItem Outbox { get; set; } = null!;

    public Guid? SubscriptionId { get; set; }

    public DeliveryStatus Status { get; set; } = DeliveryStatus.Queued;

    public int Attempts { get; set; }

    public int? PushStatusCode { get; set; }

    public string? LastError { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
