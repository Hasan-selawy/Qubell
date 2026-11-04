using Microsoft.AspNetCore.Mvc;
using Qubell.API.Filters;
using Qubell.Application.ApiModels.GuestDtos;
using Qubell.Application.Services.Abstractions;
using Qubell.Shared.Common;
namespace Qubell.API.Controllers.V1.Guest;

[TenantHostOnly]
[Route("api/v{version:apiVersion}/guest/orders/{token}")]
public sealed class PushSubscriptionsController(IPushSubscriptionService service) : BaseApiController
{
    [ProducesResponseType<ResponseModel<Guid>>(StatusCodes.Status200OK)]
    [HttpPost("push-subscriptions")] public async Task<IActionResult> Subscribe(string token, PushRequest request, CancellationToken ct) => ApiResponse(await service.SubscribeAsync(token, request, ct));
    [ProducesResponseType<ResponseModel<bool>>(StatusCodes.Status200OK)]
    [HttpDelete("push-subscriptions/{id:guid}")] public async Task<IActionResult> Unsubscribe(string token, Guid id, CancellationToken ct) => ApiResponse(await service.UnsubscribeAsync(token, id, ct));
}
