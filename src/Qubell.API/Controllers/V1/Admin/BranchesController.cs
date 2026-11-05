using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qubell.API.Filters;
using Qubell.Application.ApiModels.AdminDtos;
using Qubell.Application.ApiModels.BranchDtos;
using Qubell.Application.ApiModels.RestaurantDtos;
using Qubell.Application.Services.Abstractions;
using Qubell.Shared.Common;
namespace Qubell.API.Controllers.V1.Admin;

[Authorize(Policy = "Admin"), AdminHostOnly]
[Route("api/v{version:apiVersion}/admin/branches")]
public sealed class BranchesController(IBranchService service, IBranchGuestService guest) : BaseApiController
{
    [ProducesResponseType<ResponseModel<IReadOnlyList<BranchResponse>>>(StatusCodes.Status200OK)]
    [HttpGet("{restaurantId:guid}")] public async Task<IActionResult> List(Guid restaurantId, CancellationToken ct) => ApiResponse(await guest.ListAsync(restaurantId, ct));
    [ProducesResponseType<ResponseModel<BranchResponse>>(StatusCodes.Status200OK)]
    [HttpPost] public async Task<IActionResult> Create(BranchRequest request, CancellationToken ct) => ApiResponse(await service.CreateAsync(request, ct));
    [ProducesResponseType<ResponseModel<BranchResponse>>(StatusCodes.Status200OK)]
    [HttpPost("{restaurantId:guid}/{id:guid}/archive")] public async Task<IActionResult> Archive(Guid restaurantId, Guid id, CancellationToken ct) => ApiResponse(await service.ArchiveAsync(restaurantId, id, true, ct));
    [ProducesResponseType<ResponseModel<BranchResponse>>(StatusCodes.Status200OK)]
    [HttpPost("{restaurantId:guid}/{id:guid}/restore")] public async Task<IActionResult> Restore(Guid restaurantId, Guid id, CancellationToken ct) => ApiResponse(await service.ArchiveAsync(restaurantId, id, false, ct));
    [ProducesResponseType<ResponseModel<bool>>(StatusCodes.Status200OK)]
    [HttpPost("{restaurantId:guid}/{id:guid}/reset-password")] public async Task<IActionResult> Reset(Guid restaurantId, Guid id, PasswordRequest request, CancellationToken ct) => ApiResponse(await service.ResetAsync(restaurantId, id, request, ct));

    [ProducesResponseType<ResponseModel<Qubell.Application.ApiModels.OrderDtos.QrResponse>>(StatusCodes.Status200OK)]
    [HttpGet("{restaurantId:guid}/{id:guid}/qr")] public async Task<IActionResult> Qr(Guid restaurantId, Guid id, CancellationToken ct) => ApiResponse(await guest.QrAsync(new(restaurantId, id), ct));
}
