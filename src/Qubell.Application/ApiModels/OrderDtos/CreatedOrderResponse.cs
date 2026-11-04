namespace Qubell.Application.ApiModels.OrderDtos;

public sealed record CreatedOrderResponse(OrderResponse Order, string? GuestUrl);
