using Qubell.Application.ApiModels.OrderDtos;
using Qubell.Shared.Common;
namespace Qubell.Application.Services.Abstractions;

public interface IOrderService
{
    Task<ServiceResult<CreatedOrderResponse>> CreateAsync(CreateOrderRequest request, Guid key, CancellationToken ct);
    Task<ServiceResult<OrderResponse>> ChangeAsync(Guid id, string action, OrderChangeRequest request, CancellationToken ct);
    Task<ServiceResult<RunResponse>> ResetAsync(ResetRunRequest request, CancellationToken ct);
    Task<ServiceResult<RunResponse>> SetNextNumberAsync(SetNextNumberRequest request, CancellationToken ct);
    Task<ServiceResult<QrResponse>> QrAsync(Guid id, CancellationToken ct);
}
