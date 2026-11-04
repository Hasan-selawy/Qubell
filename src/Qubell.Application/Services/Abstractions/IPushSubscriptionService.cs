using Qubell.Application.ApiModels.GuestDtos;
using Qubell.Shared.Common;
namespace Qubell.Application.Services.Abstractions;

public interface IPushSubscriptionService
{
    Task<ServiceResult<Guid>> SubscribeAsync(string token, PushRequest request, CancellationToken ct);
    Task<ServiceResult<bool>> UnsubscribeAsync(string token, Guid id, CancellationToken ct);
}
