using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qubell.API.Filters;
using Qubell.Application.ApiModels.AdminDtos;
using Qubell.Application.ApiModels.RestaurantDtos;
using Qubell.Application.ApiModels.BranchDtos;
using Qubell.Application.Services.Abstractions;
namespace Qubell.API.Controllers.V1.Owner;
[Authorize(Policy="Owner"), TenantHostOnly]
[Route("api/v{version:apiVersion}/owner")]
public sealed class RestaurantController(IRestaurantService service) : BaseApiController
{
    [HttpGet("restaurant")] public async Task<IActionResult> Get(CancellationToken ct) => ApiResponse(await service.GetAsync(ct));
    [HttpPut("branding")] public async Task<IActionResult> Branding(BrandingRequest request,CancellationToken ct) => ApiResponse(await service.BrandingAsync(request,ct));
    [HttpPut("logo")] public async Task<IActionResult> Logo(LogoRequest request,CancellationToken ct) => ApiResponse(await service.SaveLogoAsync(request,ct));

}
