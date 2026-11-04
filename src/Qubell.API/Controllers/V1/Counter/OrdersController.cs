using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qubell.API.Filters;
using Qubell.Application.ApiModels.OrderDtos;
using Qubell.Application.Services.Abstractions;
using Qubell.Shared.Common;
namespace Qubell.API.Controllers.V1.Counter;

[Authorize(Policy = "Branch"), TenantHostOnly]
[Route("api/v{version:apiVersion}/counter/orders")]
public sealed class OrdersController(IOrderService service, IOrderQueryService query) : BaseApiController
{
    [ProducesResponseType<ResponseModel<ActiveOrdersResponse>>(StatusCodes.Status200OK)]
    [HttpGet("active")] public async Task<IActionResult> Active([FromQuery] OrderListRequest request, CancellationToken ct) => ApiResponse(await query.ActiveAsync(request, ct));
    [ProducesResponseType<ResponseModel<PagedResponse<OrderResponse>>>(StatusCodes.Status200OK)]
    [HttpGet("history")] public async Task<IActionResult> History([FromQuery] OrderListRequest request, CancellationToken ct) => ApiResponse(await query.ListAsync(request, false, ct));
    [ProducesResponseType<ResponseModel<CreatedOrderResponse>>(StatusCodes.Status200OK)]
    [HttpPost] public async Task<IActionResult> Create(CreateOrderRequest request, [FromHeader(Name = "Idempotency-Key")] Guid key, CancellationToken ct) => ApiResponse(await service.CreateAsync(request, key, ct));
    [ProducesResponseType<ResponseModel<QrResponse>>(StatusCodes.Status200OK)]
    [HttpGet("{id:guid}/qr")] public async Task<IActionResult> Qr(Guid id, CancellationToken ct) => ApiResponse(await service.QrAsync(id, ct));
    [ProducesResponseType<ResponseModel<OrderResponse>>(StatusCodes.Status200OK)]
    [HttpPost("{id:guid}/ready")] public async Task<IActionResult> Ready(Guid id, OrderChangeRequest request, CancellationToken ct) => ApiResponse(await service.ChangeAsync(id, "ready", request, ct));
    [ProducesResponseType<ResponseModel<OrderResponse>>(StatusCodes.Status200OK)]
    [HttpPost("{id:guid}/undo-ready")] public async Task<IActionResult> UndoReady(Guid id, OrderChangeRequest request, CancellationToken ct) => ApiResponse(await service.ChangeAsync(id, "undo-ready", request, ct));
    [ProducesResponseType<ResponseModel<OrderResponse>>(StatusCodes.Status200OK)]
    [HttpPost("{id:guid}/collect")] public async Task<IActionResult> Collect(Guid id, OrderChangeRequest request, CancellationToken ct) => ApiResponse(await service.ChangeAsync(id, "collect", request, ct));
    [ProducesResponseType<ResponseModel<OrderResponse>>(StatusCodes.Status200OK)]
    [HttpPost("{id:guid}/undo-collect")] public async Task<IActionResult> UndoCollect(Guid id, OrderChangeRequest request, CancellationToken ct) => ApiResponse(await service.ChangeAsync(id, "undo-collect", request, ct));
    [ProducesResponseType<ResponseModel<OrderResponse>>(StatusCodes.Status200OK)]
    [HttpPost("{id:guid}/cancel")] public async Task<IActionResult> Cancel(Guid id, OrderChangeRequest request, CancellationToken ct) => ApiResponse(await service.ChangeAsync(id, "cancel", request, ct));

}
