using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qubell.API.Filters;
using Qubell.Application.ApiModels.AdminDtos;
using Qubell.Application.ApiModels.BranchDtos;
using Qubell.Application.ApiModels.RestaurantDtos;
using Qubell.Application.Services.Abstractions;
namespace Qubell.API.Controllers.V1.PublicEndpoints;

[TenantHostOnly]
[Route("api/v{version:apiVersion}/public/logos")]
public sealed class LogosController(IRestaurantService service) : BaseApiController
{
    [HttpGet("{restaurantId:guid}/{hash}")] public async Task<IActionResult> Get(Guid restaurantId, string hash, CancellationToken ct) => FileResponse(await service.LogoAsync(restaurantId, hash, ct));

}

