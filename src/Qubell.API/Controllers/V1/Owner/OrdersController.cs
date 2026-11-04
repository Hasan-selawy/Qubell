using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qubell.API.Filters;
using Qubell.Application.ApiModels.OrderDtos;
using Qubell.Application.Services.Abstractions;
using Qubell.Shared.Common;
namespace Qubell.API.Controllers.V1.Owner;

[Authorize(Policy = "Owner"), TenantHostOnly]
[Route("api/v{version:apiVersion}/owner/orders")]
public sealed class OrdersController(IOrderQueryService service) : BaseApiController
{
    [ProducesResponseType<ResponseModel<PagedResponse<OrderResponse>>>(StatusCodes.Status200OK)]
    [HttpGet] public async Task<IActionResult> List([FromQuery] OrderListRequest request, CancellationToken ct) => ApiResponse(await service.ListAsync(request, null, ct));
}
