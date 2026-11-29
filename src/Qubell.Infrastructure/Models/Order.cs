using Qubell.Infrastructure.Models.Enums;

namespace Qubell.Infrastructure.Models;

public sealed class Order : EntityBase
{
    public Guid RestaurantId { get; set; }

    public Guid BranchId { get; set; }

    public long Run { get; set; } = 1;

    public int Number { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Preparing;

    public long Revision { get; set; }

    public long QueueSequence { get; set; }

    public Guid? CreationRequestId { get; set; }
    public DateTimeOffset? BranchClaimedAt { get; set; }

    public DateTimeOffset? ReadyAt { get; set; }

    public DateTimeOffset? CollectedAt { get; set; }

    public DateTimeOffset? CancelledAt { get; set; }
}
