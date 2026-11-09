using Microsoft.AspNetCore.Mvc;
using Qubell.Application.ApiModels.GuestDtos;
using Qubell.Application.ApiModels.OrderDtos;
using Qubell.Application.Services.Abstractions;
using Qubell.Shared.Common;
namespace Qubell.API.Controllers.V1.PublicEndpoints;

[Route("api/v{version:apiVersion}/demo")]
public sealed class DemoController(IDemoService service) : BaseApiController
{
    [ProducesResponseType<ResponseModel<bool>>(StatusCodes.Status200OK)]
    [HttpPost("start")] public async Task<IActionResult> Start(CancellationToken ct) => ApiResponse(await service.StartAsync(ct));
    [ProducesResponseType<ResponseModel<bool>>(StatusCodes.Status200OK)]
    [HttpPost("end")] public async Task<IActionResult> End(CancellationToken ct) => ApiResponse(await service.EndAsync(ct));
    [ProducesResponseType<ResponseModel<List<CreatedOrderResponse>>>(StatusCodes.Status200OK)]
    [HttpGet("orders")] public async Task<IActionResult> List(CancellationToken ct) => ApiResponse(await service.ListAsync(ct));
    [ProducesResponseType<ResponseModel<CreatedOrderResponse>>(StatusCodes.Status200OK)]
    [HttpPost("orders")] public async Task<IActionResult> Create(DemoOrderRequest request, CancellationToken ct) => ApiResponse(await service.CreateAsync(request, ct));
    [ProducesResponseType<ResponseModel<OrderResponse>>(StatusCodes.Status200OK)]
    [HttpPost("orders/{id:guid}/{operation}")] public async Task<IActionResult> Change(Guid id, string operation, OrderChangeRequest request, CancellationToken ct) => ApiResponse(await service.ChangeAsync(id, operation, request, ct));
    [ProducesResponseType<ResponseModel<QrResponse>>(StatusCodes.Status200OK)]
    [HttpGet("orders/{id:guid}/qr")] public async Task<IActionResult> Qr(Guid id, CancellationToken ct) => ApiResponse(await service.QrAsync(id, ct));
    [ProducesResponseType<ResponseModel<GuestResponse>>(StatusCodes.Status200OK)]
    [HttpGet("guest/orders/{token}")] public async Task<IActionResult> Guest(string token, CancellationToken ct) => ApiResponse(await service.GuestAsync(token, ct));
}
