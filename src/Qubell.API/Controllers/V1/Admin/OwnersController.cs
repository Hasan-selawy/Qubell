using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qubell.API.Filters;
using Qubell.Application.ApiModels.AdminDtos;
using Qubell.Application.Services.Abstractions;
using Qubell.Shared.Common;
namespace Qubell.API.Controllers.V1.Admin;

[Authorize(Policy = "Admin"), AdminHostOnly]
[Route("api/v{version:apiVersion}/admin/owners")]
public sealed class OwnersController(IAdminService service) : BaseApiController
{
    [ProducesResponseType<ResponseModel<IReadOnlyList<OwnerResponse>>>(StatusCodes.Status200OK)]
    [HttpGet] public async Task<IActionResult> List(CancellationToken ct) => ApiResponse(await service.ListOwnersAsync(ct));
    [ProducesResponseType<ResponseModel<OwnerResponse>>(StatusCodes.Status200OK)]
    [HttpPost] public async Task<IActionResult> Create(CreateOwnerRequest request, CancellationToken ct) => ApiResponse(await service.CreateOwnerAsync(request, ct));
    [ProducesResponseType<ResponseModel<bool>>(StatusCodes.Status200OK)]
    [HttpPost("{id:guid}/reset-password")] public async Task<IActionResult> Reset(Guid id, PasswordRequest request, CancellationToken ct) => ApiResponse(await service.ResetOwnerAsync(id, request, ct));
    [ProducesResponseType<ResponseModel<bool>>(StatusCodes.Status200OK)]
    [HttpPost("{id:guid}/disable")] public async Task<IActionResult> Disable(Guid id, CancellationToken ct) => ApiResponse(await service.DisableOwnerAsync(id, ct));
}
