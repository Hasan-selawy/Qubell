using FluentValidation;
using Qubell.Application.ApiModels.GuestDtos;
using Qubell.Application.Services.Abstractions;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;
using Qubell.Infrastructure.Repositories.Abstractions;
using Qubell.Infrastructure.UnitOfWork.Abstractions;
using Qubell.Shared.Common;
namespace Qubell.Application.Services;

public sealed class PushSubscriptionService(GuestService guests, IPushSubscriptionRepository subscriptions, IOrderRepository orders, IUnitOfWork uow, IValidator<PushRequest> validator) : IPushSubscriptionService
{
    public async Task<ServiceResult<Guid>> SubscribeAsync(string token, PushRequest request, CancellationToken ct)
    {
        if (await guests.ResolveAsync(token, ct) is not { } link) { return ServiceResult<Guid>.Fail(ErrorType.NotFound, "guest.not_found", "Not found."); }
        if (await ServiceValidation.CheckAsync<PushRequest, Guid>(request, validator, ct) is { } invalid) { return invalid; }
        await uow.BeginAsync(ct);
        if (await orders.LockCounterAsync(link.Order.RestaurantId, link.Order.BranchId, ct) is null || await guests.ResolveAsync(token, ct) is not { } fresh) { await uow.RollbackAsync(ct); return ServiceResult<Guid>.Fail(ErrorType.NotFound, "guest.not_found", "Not found."); }
        link = fresh;
        if (link.Order.Status is OrderStatus.Collected or OrderStatus.Cancelled) { await uow.RollbackAsync(ct); return ServiceResult<Guid>.Fail(ErrorType.Conflict, "push.order_closed", "Order closed."); }
        var item = await subscriptions.FindAsync(link.Order.RestaurantId, link.OrderId, request.Endpoint, ct);
        if (item is null)
        {
            if (await subscriptions.CountAsync(link.Order.RestaurantId, link.OrderId, ct) >= 5) { await uow.RollbackAsync(ct); return ServiceResult<Guid>.Fail(ErrorType.Conflict, "push.device_limit", "Five devices already subscribed."); }
            item = new PushSubscription { Id = Guid.CreateVersion7(), RestaurantId = link.Order.RestaurantId, BranchId = link.Order.BranchId, OrderId = link.OrderId, Endpoint = request.Endpoint }; subscriptions.Add(item);
        }
        item.GuestLinkId = link.Id; item.P256dh = request.P256dh; item.Auth = request.Auth; item.Language = Enum.Parse<Language>(request.Language); item.ExpiresAt = link.ExpiresAt;
        await uow.CommitAsync(ct); return ServiceResult<Guid>.Success(item.Id);
    }
    public async Task<ServiceResult<bool>> UnsubscribeAsync(string token, Guid id, CancellationToken ct)
    {
        if (await guests.ResolveAsync(token, ct) is not { } link) { return ServiceResult<bool>.Fail(ErrorType.NotFound, "guest.not_found", "Not found."); }
        if (await subscriptions.FindAsync(link.Order.RestaurantId, link.OrderId, id, ct) is not { } subscription) { return ServiceResult<bool>.Fail(ErrorType.NotFound, "push.not_found", "Not found."); }
        subscriptions.Remove(subscription); await uow.CommitAsync(ct); return ServiceResult<bool>.Success(true);
    }
}
