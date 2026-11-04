using Qubell.Shared.Common;
namespace Qubell.Application.ApiModels.OrderDtos;

public sealed record ActiveOrdersResponse(PagedResponse<OrderResponse> Orders, RunResponse Numbering);
