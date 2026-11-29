using Microsoft.AspNetCore.Mvc;
using Qubell.API.Filters;
using Qubell.Application.ApiModels.GuestDtos;
using Qubell.Application.Services.Abstractions;
using Qubell.Shared.Common;
namespace Qubell.API.Controllers.V1.Guest;

[TenantHostOnly]
[Route("api/v{version:apiVersion}/guest/branches")]
public sealed class GuestBranchesController(IBranchGuestService service) : BaseApiController
{
    [ProducesResponseType<ResponseModel<BranchGuestResponse>>(StatusCodes.Status200OK)]
    [HttpGet("{id:guid}")] public async Task<IActionResult> Get(Guid id, CancellationToken ct) => ApiResponse(await service.GetAsync(id, ct));
    [ProducesResponseType<ResponseModel<BranchLookupResponse>>(StatusCodes.Status200OK)]
    [HttpPost("lookup")] public async Task<IActionResult> Lookup(BranchLookupRequest request, CancellationToken ct) => ApiResponse(await service.LookupAsync(request, ct));
    [ProducesResponseType<ResponseModel<BranchLookupResponse>>(StatusCodes.Status200OK)]
    [HttpPost("{id:guid}/latest")] public async Task<IActionResult> Latest(Guid id, CancellationToken ct) => ApiResponse(await service.LatestAsync(id, ct));
}
