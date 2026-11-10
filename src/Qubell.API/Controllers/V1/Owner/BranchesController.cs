using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qubell.API.Filters;
using Qubell.Application.ApiModels.AdminDtos;
using Qubell.Application.ApiModels.BranchDtos;
using Qubell.Application.ApiModels.RestaurantDtos;
using Qubell.Application.Services.Abstractions;
using Qubell.Shared.Common;
namespace Qubell.API.Controllers.V1.Owner;

[Authorize(Policy = "Owner"), TenantHostOnly]
[Route("api/v{version:apiVersion}/owner/branches")]
public sealed class BranchesController(IBranchService service, IBranchGuestService guest, ICurrentTenant tenant) : BaseApiController
{
    [ProducesResponseType<ResponseModel<IReadOnlyList<BranchResponse>>>(StatusCodes.Status200OK)]
    [HttpGet] public async Task<IActionResult> List(CancellationToken ct) => ApiResponse(await service.ListAsync(ct));
    [ProducesResponseType<ResponseModel<BranchResponse>>(StatusCodes.Status200OK)]
    [HttpPut("{id:guid}/review-url")] public async Task<IActionResult> Review(Guid id, ReviewUrlRequest request, CancellationToken ct) => ApiResponse(await service.ReviewAsync(id, request, ct));
    [ProducesResponseType<ResponseModel<bool>>(StatusCodes.Status200OK)]
    [HttpPost("{id:guid}/reset-password")] public async Task<IActionResult> Reset(Guid id, PasswordRequest request, CancellationToken ct) => ApiResponse(await service.ResetOwnedAsync(id, request, ct));

    [ProducesResponseType<ResponseModel<Qubell.Application.ApiModels.OrderDtos.QrResponse>>(StatusCodes.Status200OK)]
    [HttpGet("{id:guid}/qr")] public async Task<IActionResult> Qr(Guid id, CancellationToken ct) => ApiResponse(await guest.QrAsync(new(tenant.RestaurantId ?? Guid.Empty, id), ct));
}
