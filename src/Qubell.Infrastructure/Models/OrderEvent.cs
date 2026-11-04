using Qubell.Infrastructure.Models.Enums;

namespace Qubell.Infrastructure.Models;

public sealed class OrderEvent
{
    public long Id { get; set; }

    public Guid OrderId { get; set; }

    public Guid RestaurantId { get; set; }

    public Guid BranchId { get; set; }

    public OrderEventType Type { get; set; }

    public OrderStatus? FromStatus { get; set; }

    public OrderStatus ToStatus { get; set; }

    public long OrderRevision { get; set; }

    public EventActor Actor { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
