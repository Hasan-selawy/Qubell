using Qubell.Application.ApiModels.OrderDtos;
using Qubell.Shared.Common;
namespace Qubell.Application.Services.Abstractions;

public interface IOrderQueryService
{
    Task<ServiceResult<ActiveOrdersResponse>> ActiveAsync(OrderListRequest request, CancellationToken ct);
    Task<ServiceResult<PagedResponse<OrderResponse>>> ListAsync(OrderListRequest request, bool? active, CancellationToken ct);
}
