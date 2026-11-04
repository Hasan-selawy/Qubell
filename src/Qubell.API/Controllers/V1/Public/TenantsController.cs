using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qubell.API.Filters;
using Qubell.Application.ApiModels.AdminDtos;
using Qubell.Application.ApiModels.BranchDtos;
using Qubell.Application.ApiModels.RestaurantDtos;
using Qubell.Application.Services.Abstractions;
using Qubell.Shared.Common;
namespace Qubell.API.Controllers.V1.PublicEndpoints;

[TenantHostOnly]
[Route("api/v{version:apiVersion}/public/tenants")]
public sealed class TenantsController(IRestaurantService service) : BaseApiController
{
    [ProducesResponseType<ResponseModel<RestaurantResponse>>(StatusCodes.Status200OK)]
    [HttpGet("{slug}/branding")] public async Task<IActionResult> Branding(string slug, CancellationToken ct) => ApiResponse(await service.PublicAsync(slug, ct));

}

