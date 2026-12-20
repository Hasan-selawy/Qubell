using System.Text.Json;
using FluentValidation;
using Microsoft.Extensions.Options;
using Qubell.Application.ApiModels.OrderDtos;
using Qubell.Application.Mappers;
using Qubell.Application.Options;
using Qubell.Application.Services.Abstractions;
using Qubell.Infrastructure.Integrations.Qr.Abstractions;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;
using Qubell.Infrastructure.Repositories.Abstractions;
using Qubell.Infrastructure.UnitOfWork.Abstractions;
using Qubell.Shared.Common;
using Qubell.Shared.Events;
using Qubell.Shared.Utilities;
namespace Qubell.Application.Services;

public sealed class OrderService(IOrderRepository orders, IRestaurantRepository restaurants, IAccountRepository accounts, IUnitOfWork uow, ICurrentTenant tenant, ICurrentUser current,
    IValidator<CreateOrderRequest> createValidator, IValidator<OrderChangeRequest> changeValidator, IValidator<ResetRunRequest> resetValidator, IValidator<SetNextNumberRequest> nextNumberValidator,
    IOptions<AppOptions> options, IQrRenderer qr, IOrderSignals signals, TimeProvider clock) : IOrderService
{
    private bool Branch => current.Kind == "Branch" && current.BranchId.HasValue && tenant.RestaurantId.HasValue;
    public async Task<ServiceResult<CreatedOrderResponse>> CreateAsync(CreateOrderRequest request, Guid key, CancellationToken ct)
    {
        if (!Branch) { return ServiceResult<CreatedOrderResponse>.Fail(ErrorType.Forbidden, "auth.forbidden", "Access denied."); }
        if (key == Guid.Empty) { return ServiceResult<CreatedOrderResponse>.Fail(ErrorType.Validation, "order.idempotency_key", "Send a UUID Idempotency-Key."); }
        if (await ServiceValidation.CheckAsync<CreateOrderRequest, CreatedOrderResponse>(request, createValidator, ct) is { } invalid) { return invalid; }
        var rid = tenant.RestaurantId!.Value; var bid = current.BranchId!.Value;
        await uow.BeginAsync(ct);
        if (await orders.LockCounterAsync(rid, bid, ct) is not { } counter || await restaurants.FindAsync(rid, false, ct) is not { ArchivedAt: null } restaurant) { await uow.RollbackAsync(ct); return ServiceResult<CreatedOrderResponse>.Fail(ErrorType.NotFound, "branch.not_found", "Not found."); }
        if (await orders.CreationAsync(rid, bid, key, ct) is { } existing)
        {
            var existingUrl = existing.Status == OrderStatus.Cancelled ? null : Issue(existing, restaurant);
            await uow.CommitAsync(ct); return ServiceResult<CreatedOrderResponse>.Success(new(OrderMapper.Map(existing), existingUrl));
        }
        int number;
        if (restaurant.OrderNumberingMode == OrderNumberingMode.Manual)
        {
            if (request.Number is not { } manual) { await uow.RollbackAsync(ct); return ServiceResult<CreatedOrderResponse>.Fail(ErrorType.Validation, "order.number_required", "Enter a receipt number."); }
            number = manual;
            if (await orders.ReservedAsync(rid, bid, counter.Run, number, null, ct)) { await uow.RollbackAsync(ct); return ServiceResult<CreatedOrderResponse>.Fail(ErrorType.Conflict, "order.number_unavailable", "Receipt number reserved."); }
        }
        else
        {
            if (request.Number.HasValue) { await uow.RollbackAsync(ct); return ServiceResult<CreatedOrderResponse>.Fail(ErrorType.Validation, "order.automatic_number", "Automatic mode assigns the receipt number."); }
            do
            {
                if (counter.LastNumber == int.MaxValue) { await uow.RollbackAsync(ct); return ServiceResult<CreatedOrderResponse>.Fail(ErrorType.Conflict, "order.number_exhausted", "Reset numbering after clearing orders."); }
                number = ++counter.LastNumber;
            } while (await orders.ReservedAsync(rid, bid, counter.Run, number, null, ct));
        }
        var order = new Order { Id = Guid.CreateVersion7(), RestaurantId = rid, BranchId = bid, Run = counter.Run, Number = number, CreationRequestId = key, QueueSequence = await orders.NextSequenceAsync(ct), CreatedAt = clock.GetUtcNow() };
        orders.Add(order); counter.QueueRevision++; Event(order, null, OrderEventType.OrderCreated);
        var url = Issue(order, restaurant);
        await uow.CommitAsync(ct); await signals.ChangedAsync(rid, bid, order.Id, order.Revision, ct);
        return ServiceResult<CreatedOrderResponse>.Success(new(OrderMapper.Map(order), url));
    }
    public async Task<ServiceResult<OrderResponse>> ChangeAsync(Guid id, string action, OrderChangeRequest request, CancellationToken ct)
    {
        if (!Branch) { return ServiceResult<OrderResponse>.Fail(ErrorType.Forbidden, "auth.forbidden", "Access denied."); }
        if (await ServiceValidation.CheckAsync<OrderChangeRequest, OrderResponse>(request, changeValidator, ct) is { } invalid) { return invalid; }
        var rid = tenant.RestaurantId!.Value; var bid = current.BranchId!.Value;
        await uow.BeginAsync(ct);
        if (await orders.LockCounterAsync(rid, bid, ct) is not { } counter || await orders.FindAsync(rid, bid, id, ct) is not { } order) { await uow.RollbackAsync(ct); return ServiceResult<OrderResponse>.Fail(ErrorType.NotFound, "order.not_found", "Not found."); }
        if (order.Revision != request.ExpectedRevision) { await uow.RollbackAsync(ct); return ServiceResult<OrderResponse>.Fail(ErrorType.Conflict, "order.stale_revision", "Refresh the order."); }
        var from = order.Status; var now = clock.GetUtcNow(); var evt = OrderEventType.OrderStatusChanged;
        var valid = action switch { "ready" => from == OrderStatus.Preparing, "undo-ready" => from == OrderStatus.Ready, "collect" => from == OrderStatus.Ready, "undo-collect" => from == OrderStatus.Collected && order.CollectedAt.HasValue && now < order.CollectedAt.Value + OrderPolicy.CollectionUndoWindow, "cancel" => from is OrderStatus.Preparing or OrderStatus.Ready, _ => false };
        if (!valid) { await uow.RollbackAsync(ct); return ServiceResult<OrderResponse>.Fail(ErrorType.Conflict, "order.invalid_transition", "Order cannot make this transition."); }
        switch (action)
        {
            case "ready": order.Status = OrderStatus.Ready; order.ReadyAt = now; break;
            case "undo-ready": order.Status = OrderStatus.Preparing; order.ReadyAt = null; evt = OrderEventType.OrderReadyUndone; break;
            case "collect": order.Status = OrderStatus.Collected; order.CollectedAt = now; break;
            case "undo-collect":
                if (await orders.ReservedAsync(rid, bid, 0, order.Number, order.Id, ct)) { await uow.RollbackAsync(ct); return ServiceResult<OrderResponse>.Fail(ErrorType.Conflict, "order.number_unavailable", "Receipt number reserved."); }
                order.Status = OrderStatus.Ready; order.CollectedAt = null; evt = OrderEventType.OrderCollectionUndone; break;
            case "cancel": order.Status = OrderStatus.Cancelled; order.CancelledAt = now; evt = OrderEventType.OrderCancelled; break;
        }
        order.Revision++; counter.QueueRevision++; Event(order, from, evt);
        if (action == "ready") { orders.AddOutbox(new NotificationOutboxItem { Id = Guid.CreateVersion7(), RestaurantId = rid, BranchId = bid, OrderId = id, OrderRevision = order.Revision, Topic = OutboxTopic.OrderReady, AvailableAt = now, Payload = System.Text.Json.JsonSerializer.Serialize(new OrderReadyPayload(id, order.Revision, order.Number)) }); }
        if (action is "undo-ready" or "cancel" or "collect") { await orders.ExpireOutboxAsync(rid, bid, id, ct); }
        if (action is "cancel" or "collect") { await orders.ClearPushAsync(rid, bid, id, ct); }
        if (action == "cancel") { await orders.RevokeLinksAsync(rid, bid, id, now, ct); }
        await uow.CommitAsync(ct); await signals.ChangedAsync(rid, bid, id, order.Revision, ct);
        return ServiceResult<OrderResponse>.Success(OrderMapper.Map(order));
    }
    public async Task<ServiceResult<RunResponse>> ResetAsync(ResetRunRequest request, CancellationToken ct)
    {
        if (!Branch) { return ServiceResult<RunResponse>.Fail(ErrorType.Forbidden, "auth.forbidden", "Access denied."); }
        if (await ServiceValidation.CheckAsync<ResetRunRequest, RunResponse>(request, resetValidator, ct) is { } invalid) { return invalid; }
        var rid = tenant.RestaurantId!.Value; var bid = current.BranchId!.Value; await uow.BeginAsync(ct);
        if (await orders.LockCounterAsync(rid, bid, ct) is not { } counter) { await uow.RollbackAsync(ct); return ServiceResult<RunResponse>.Fail(ErrorType.NotFound, "branch.not_found", "Not found."); }
        if (counter.Run != request.ExpectedRun || counter.Run == long.MaxValue || await orders.BlockersAsync(rid, bid, clock.GetUtcNow() - OrderPolicy.CollectionUndoWindow, ct)) { await uow.RollbackAsync(ct); return ServiceResult<RunResponse>.Fail(ErrorType.Conflict, "order.reset_blocked", "Refresh and clear active and undoable orders."); }
        counter.Run++; counter.LastNumber = 0; counter.QueueRevision++;
        await uow.CommitAsync(ct); return ServiceResult<RunResponse>.Success(new(counter.Run, counter.LastNumber, counter.QueueRevision));
    }
    public async Task<ServiceResult<RunResponse>> SetNextNumberAsync(SetNextNumberRequest request, CancellationToken ct)
    {
        if (!Branch || current.UserId is not { } actorId)
        {
            return ServiceResult<RunResponse>.Fail(ErrorType.Forbidden, "auth.forbidden", "Access denied.");
        }
        if (await ServiceValidation.CheckAsync<SetNextNumberRequest, RunResponse>(request, nextNumberValidator, ct) is { } invalid) { return invalid; }

        var rid = tenant.RestaurantId!.Value;
        var bid = current.BranchId!.Value;
        await uow.BeginAsync(ct);
        if (await orders.LockCounterAsync(rid, bid, ct) is not { } counter ||
            await restaurants.FindAsync(rid, false, ct) is not { ArchivedAt: null } restaurant)
        {
            await uow.RollbackAsync(ct);
            return ServiceResult<RunResponse>.Fail(ErrorType.NotFound, "branch.not_found", "Not found.");
        }
        if (counter.Run != request.ExpectedRun)
        {
            await uow.RollbackAsync(ct);
            return ServiceResult<RunResponse>.Fail(ErrorType.Conflict, "order.stale_run", "The numbering run changed. Try again.");
        }
        if (restaurant.OrderNumberingMode != OrderNumberingMode.Auto)
        {
            await uow.RollbackAsync(ct);
            return ServiceResult<RunResponse>.Fail(ErrorType.Validation, "order.manual_numbering", "This branch uses manual receipt numbers.");
        }

        var previousLastNumber = counter.LastNumber;
        counter.LastNumber = request.NextNumber - 1;
        counter.QueueRevision++;
        accounts.Audit(new AdminAuditLog
        {
            ActorUserId = actorId,
            Action = "branch.set_next_number",
            EntityType = "branch",
            EntityId = bid,
            Data = JsonSerializer.Serialize(new { counter.Run, PreviousLastNumber = previousLastNumber, request.NextNumber }),
            CreatedAt = clock.GetUtcNow(),
        });
        await uow.CommitAsync(ct);
        return ServiceResult<RunResponse>.Success(new(counter.Run, counter.LastNumber, counter.QueueRevision));
    }

    public async Task<ServiceResult<QrResponse>> QrAsync(Guid id, CancellationToken ct)
    {
        if (!Branch) { return ServiceResult<QrResponse>.Fail(ErrorType.Forbidden, "auth.forbidden", "Access denied."); }
        var rid = tenant.RestaurantId!.Value; var bid = current.BranchId!.Value; await uow.BeginAsync(ct);
        if (await orders.LockCounterAsync(rid, bid, ct) is null || await orders.FindAsync(rid, bid, id, ct) is not { } order || order.Status == OrderStatus.Cancelled || await restaurants.FindAsync(rid, false, ct) is not { } restaurant) { await uow.RollbackAsync(ct); return ServiceResult<QrResponse>.Fail(ErrorType.NotFound, "order.not_found", "Not found."); }
        var url = Issue(order, restaurant); var image = await qr.RenderAsync(url, ct); await uow.CommitAsync(ct); return ServiceResult<QrResponse>.Success(new(url, image));
    }
    private string Issue(Order order, Restaurant restaurant)
    {
        var token = SecureToken.Create(); orders.AddLink(new GuestLink { Id = Guid.CreateVersion7(), OrderId = order.Id, TokenHash = Sha256.Hash(token), ExpiresAt = clock.GetUtcNow().AddHours(24) });
        return options.Value.TenantUrl(restaurant.Slug, $"/o/{token}");
    }
    private void Event(Order order, OrderStatus? from, OrderEventType type) => orders.AddEvent(new OrderEvent { OrderId = order.Id, RestaurantId = order.RestaurantId, BranchId = order.BranchId, Type = type, FromStatus = from, ToStatus = order.Status, OrderRevision = order.Revision, Actor = EventActor.BranchAccount, CreatedAt = clock.GetUtcNow() });
}
