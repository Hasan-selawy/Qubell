using Microsoft.AspNetCore.Mvc;
using Qubell.API.Filters;
using Qubell.Application.ApiModels.GuestDtos;
using Qubell.Application.Services.Abstractions;
namespace Qubell.API.Controllers.V1.Guest;
[TenantHostOnly]
[Route("api/v{version:apiVersion}/guest/orders/{token}")]
public sealed class GuestOrdersController(IGuestService service) : BaseApiController {
    [HttpGet] public async Task<IActionResult> Get(string token,CancellationToken ct) => ApiResponse(await service.GetAsync(token,ct));
}
