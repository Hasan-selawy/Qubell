using Qubell.Application.ApiModels.GuestDtos;
using Qubell.Application.ApiModels.OrderDtos;
using Qubell.Shared.Common;
namespace Qubell.Application.Services.Abstractions;

public interface IDemoService
{
    Task<ServiceResult<bool>> StartAsync(CancellationToken ct);
    Task<ServiceResult<bool>> EndAsync(CancellationToken ct);
    Task<ServiceResult<List<CreatedOrderResponse>>> ListAsync(CancellationToken ct);
    Task<ServiceResult<CreatedOrderResponse>> CreateAsync(DemoOrderRequest request, CancellationToken ct);
    Task<ServiceResult<OrderResponse>> ChangeAsync(Guid id, string action, OrderChangeRequest request, CancellationToken ct);
    Task<ServiceResult<QrResponse>> QrAsync(Guid id, CancellationToken ct);
    Task<ServiceResult<GuestResponse>> GuestAsync(string token, CancellationToken ct);
}
