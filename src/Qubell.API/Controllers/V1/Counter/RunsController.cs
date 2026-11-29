using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qubell.API.Filters;
using Qubell.Application.ApiModels.OrderDtos;
using Qubell.Application.Services.Abstractions;
using Qubell.Shared.Common;
namespace Qubell.API.Controllers.V1.Counter;

[Authorize(Policy = "Branch"), TenantHostOnly]
[Route("api/v{version:apiVersion}/counter/runs")]
public sealed class RunsController(IOrderService service) : BaseApiController
{
    [ProducesResponseType<ResponseModel<RunResponse>>(StatusCodes.Status200OK)]
    [HttpPost("reset")] public async Task<IActionResult> Reset(ResetRunRequest request, CancellationToken ct) => ApiResponse(await service.ResetAsync(request, ct));

    [ProducesResponseType<ResponseModel<RunResponse>>(StatusCodes.Status200OK)]
    [HttpPost("next-number")]
    public async Task<IActionResult> SetNextNumber(SetNextNumberRequest request, CancellationToken ct) =>
        ApiResponse(await service.SetNextNumberAsync(request, ct));
}
