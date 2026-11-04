using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qubell.API.Filters;
using Qubell.Application.ApiModels.AdminDtos;
using Qubell.Application.ApiModels.RestaurantDtos;
using Qubell.Application.ApiModels.BranchDtos;
using Qubell.Application.Services.Abstractions;
namespace Qubell.API.Controllers.V1.Owner;
[Authorize(Policy="Owner"), TenantHostOnly]
[Route("api/v{version:apiVersion}/owner/branches")]
public sealed class BranchesController(IBranchService service) : BaseApiController
{
    [HttpGet] public async Task<IActionResult> List(CancellationToken ct) => ApiResponse(await service.ListAsync(ct));
    [HttpPut("{id:guid}/review-url")] public async Task<IActionResult> Review(Guid id,ReviewUrlRequest request,CancellationToken ct) => ApiResponse(await service.ReviewAsync(id,request,ct));
    [HttpPost("{id:guid}/reset-password")] public async Task<IActionResult> Reset(Guid id,PasswordRequest request,CancellationToken ct) => ApiResponse(await service.ResetOwnedAsync(id,request,ct));

}
