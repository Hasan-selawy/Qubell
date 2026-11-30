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
[Route("api/v{version:apiVersion}/admin/restaurants")]
public sealed class RestaurantsController(IRestaurantService service) : BaseApiController
{
    [ProducesResponseType<ResponseModel<IReadOnlyList<RestaurantResponse>>>(StatusCodes.Status200OK)]
    [HttpGet] public async Task<IActionResult> List(CancellationToken ct) => ApiResponse(await service.ListAsync(ct));
    [ProducesResponseType<ResponseModel<RestaurantResponse>>(StatusCodes.Status200OK)]
    [HttpPost] public async Task<IActionResult> Create(RestaurantRequest request, CancellationToken ct) => ApiResponse(await service.CreateAsync(request, ct));
    [ProducesResponseType<ResponseModel<RestaurantResponse>>(StatusCodes.Status200OK)]
    [HttpPut("{id:guid}")] public async Task<IActionResult> Update(Guid id, UpdateRestaurantRequest request, CancellationToken ct) => ApiResponse(await service.UpdateAsync(id, request, ct));
    [ProducesResponseType<ResponseModel<RestaurantResponse>>(StatusCodes.Status200OK)]
    [HttpPost("{id:guid}/archive")] public async Task<IActionResult> Archive(Guid id, CancellationToken ct) => ApiResponse(await service.ArchiveAsync(id, true, ct));
    [ProducesResponseType<ResponseModel<RestaurantResponse>>(StatusCodes.Status200OK)]
    [HttpPost("{id:guid}/restore")] public async Task<IActionResult> Restore(Guid id, CancellationToken ct) => ApiResponse(await service.ArchiveAsync(id, false, ct));
    [ProducesResponseType<ResponseModel<RestaurantResponse>>(StatusCodes.Status200OK)]
    [HttpPut("{id:guid}/numbering-mode")] public async Task<IActionResult> Numbering(Guid id, NumberingModeRequest request, CancellationToken ct) => ApiResponse(await service.NumberingAsync(id, request, ct));
    [ProducesResponseType<ResponseModel<RestaurantResponse>>(StatusCodes.Status200OK)]
    [HttpPut("{id:guid}/branding")] public async Task<IActionResult> Branding(Guid id, BrandingRequest request, CancellationToken ct) => ApiResponse(await service.AdminBrandingAsync(id, request, ct));
    [ProducesResponseType<ResponseModel<LogoResponse>>(StatusCodes.Status200OK)]
    [HttpPut("{id:guid}/logo")] public async Task<IActionResult> Logo(Guid id, LogoRequest request, CancellationToken ct) => ApiResponse(await service.AdminSaveLogoAsync(id, request, ct));

}
