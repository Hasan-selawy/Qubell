using Qubell.Infrastructure.Models.Enums;

namespace Qubell.Infrastructure.Models;

public sealed class NotificationOutboxItem : EntityBase
{
    public Guid RestaurantId { get; set; }

    public Guid BranchId { get; set; }

    public Guid OrderId { get; set; }

    public long OrderRevision { get; set; }

    public OutboxTopic Topic { get; set; }

    /// <summary>JSON text stored as jsonb.</summary>
    public string Payload { get; set; } = "{}";

    public OutboxStatus Status { get; set; } = OutboxStatus.Pending;

    public int Attempts { get; set; }

    public DateTimeOffset AvailableAt { get; set; }

    public DateTimeOffset? LockedUntil { get; set; }

    public DateTimeOffset? ProcessedAt { get; set; }

    public string? LastError { get; set; }
}
