namespace Qubell.Infrastructure.Models.Enums;

public enum OrderEventType
{
    OrderCreated,
    OrderStatusChanged,
    OrderReadyUndone,
    OrderCollectionUndone,
    OrderCancelled,
}
