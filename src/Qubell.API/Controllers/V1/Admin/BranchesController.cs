using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qubell.API.Filters;
using Qubell.Application.ApiModels.AdminDtos;
using Qubell.Application.ApiModels.RestaurantDtos;
using Qubell.Application.ApiModels.BranchDtos;
using Qubell.Application.Services.Abstractions;
namespace Qubell.API.Controllers.V1.Admin;
[Authorize(Policy="Admin"), AdminHostOnly]
[Route("api/v{version:apiVersion}/admin/branches")]
public sealed class BranchesController(IBranchService service) : BaseApiController
{
    [HttpPost] public async Task<IActionResult> Create(BranchRequest request,CancellationToken ct) => ApiResponse(await service.CreateAsync(request,ct));
    [HttpPost("{restaurantId:guid}/{id:guid}/archive")] public async Task<IActionResult> Archive(Guid restaurantId,Guid id,CancellationToken ct) => ApiResponse(await service.ArchiveAsync(restaurantId,id,true,ct));
    [HttpPost("{restaurantId:guid}/{id:guid}/restore")] public async Task<IActionResult> Restore(Guid restaurantId,Guid id,CancellationToken ct) => ApiResponse(await service.ArchiveAsync(restaurantId,id,false,ct));
    [HttpPost("{restaurantId:guid}/{id:guid}/reset-password")] public async Task<IActionResult> Reset(Guid restaurantId,Guid id,PasswordRequest request,CancellationToken ct) => ApiResponse(await service.ResetAsync(restaurantId,id,request,ct));

}
