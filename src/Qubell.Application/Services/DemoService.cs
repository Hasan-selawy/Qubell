using System.Security.Cryptography;
using System.Text;
using FluentValidation;
using Microsoft.Extensions.Options;
using Qubell.Application.ApiModels.GuestDtos;
using Qubell.Application.ApiModels.OrderDtos;
using Qubell.Application.Options;
using Qubell.Application.Services.Abstractions;
using Qubell.Infrastructure.Integrations.Qr.Abstractions;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Repositories.Abstractions;
using Qubell.Infrastructure.UnitOfWork.Abstractions;
using Qubell.Shared.Common;
using Qubell.Shared.Utilities;
namespace Qubell.Application.Services;

public sealed class DemoService(IDemoRepository repository, IUnitOfWork uow, IDemoContext context, TimeProvider clock,
 IOptions<AppOptions> options, IValidator<DemoOrderRequest> createValidator, IValidator<OrderChangeRequest> changeValidator, IQrRenderer qr) : IDemoService
{
    private DateTimeOffset Now => clock.GetUtcNow();
    private DateTimeOffset Window => new(Now.Year, Now.Month, Now.Day, Now.Hour, 0, 0, TimeSpan.Zero);
    private static string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    private static bool Valid(string? token) => token is { Length: 64 } && token.All(Uri.IsHexDigit);
    private static string GuestToken(string token, Guid id) => Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(token), Encoding.UTF8.GetBytes(id.ToString("D"))));
    private static ServiceResult<T> Fail<T>(ErrorType type, string code) => ServiceResult<T>.Fail(type, code, "Demo request could not be completed.");
    private async Task<DemoSession?> Active(CancellationToken ct)
    {
        if (!context.IsPublicHost || !Valid(context.Token)) return null;
        var session = await repository.SessionAsync(Hash(context.Token!), ct);
        if (session is null || session.ExpiresAt <= Now) { context.Clear(); return null; }
        return session;
    }
    public async Task<ServiceResult<bool>> StartAsync(CancellationToken ct)
    {
        if (!context.IsPublicHost) return Fail<bool>(ErrorType.NotFound, "demo.not_found");
        await uow.BeginAsync(ct);
        if (await Active(ct) is not null) { await uow.CommitAsync(ct); return ServiceResult<bool>.Success(true); }
        await repository.PurgeAsync(Now, ct);
        var address = await repository.BudgetAsync("start:" + Hash(context.Address), Window, 5, ct);
        var global = await repository.BudgetAsync("start:global", Window, 100, ct);
        if (!address || !global) { await uow.CommitAsync(ct); return Fail<bool>(ErrorType.Throttled, "demo.rate_limit"); }
        var token = SecureToken.Create(); var session = new DemoSession { Id = Guid.CreateVersion7(), CounterHash = Hash(token), ExpiresAt = Now.AddMinutes(30) };
        repository.Add(session); await uow.CommitAsync(ct); context.IssueCookie(token, session.ExpiresAt); return ServiceResult<bool>.Success(true);
    }
    public async Task<ServiceResult<bool>> EndAsync(CancellationToken ct)
    {
        await uow.BeginAsync(ct); var session = await Active(ct); if (session is not null) repository.Remove(session);
        await uow.CommitAsync(ct); context.Clear(); return ServiceResult<bool>.Success(true);
    }
    private async Task<ServiceResult<T>> Counter<T>(bool write, Func<DemoSession, List<DemoOrder>, Task<ServiceResult<T>>> run, CancellationToken ct)
    {
        await uow.BeginAsync(ct); var session = await Active(ct);
        if (session is null) { await uow.RollbackAsync(ct); return Fail<T>(ErrorType.Unauthenticated, "demo.ended"); }
        if (!await repository.BudgetAsync((write ? "write:" : "read:") + session.Id, Window, write ? 200 : 8000, ct)) { await uow.CommitAsync(ct); return Fail<T>(ErrorType.Throttled, "demo.rate_limit"); }
        var result = await run(session, await repository.OrdersAsync(session.Id, ct)); await uow.CommitAsync(ct); return result;
    }
    public Task<ServiceResult<List<CreatedOrderResponse>>> ListAsync(CancellationToken ct) => Counter(false, (session, orders) => Task.FromResult(ServiceResult<List<CreatedOrderResponse>>.Success(orders.Select(o => Created(o)).ToList())), ct);
    public async Task<ServiceResult<CreatedOrderResponse>> CreateAsync(DemoOrderRequest request, CancellationToken ct)
    {
        if (await ServiceValidation.CheckAsync<DemoOrderRequest, CreatedOrderResponse>(request, createValidator, ct) is { } invalid) return invalid;
        return await Counter(true, (session, orders) =>
        {
            var existing = orders.SingleOrDefault(o => o.Id == request.Key);
            if (existing is not null) return Task.FromResult(existing.Number == request.Number ? ServiceResult<CreatedOrderResponse>.Success(Created(existing)) : Fail<CreatedOrderResponse>(ErrorType.Conflict, "ORDER_NUMBER_UNAVAILABLE"));
            if (orders.Count >= 20) return Task.FromResult(Fail<CreatedOrderResponse>(ErrorType.Conflict, "ORDER_LIMIT"));
            if (orders.Any(o => o.Number == request.Number)) return Task.FromResult(Fail<CreatedOrderResponse>(ErrorType.Conflict, "ORDER_NUMBER_UNAVAILABLE"));
            var order = new DemoOrder { Id = request.Key, SessionId = session.Id, Number = request.Number, GuestHash = Hash(GuestToken(context.Token!, request.Key)), Sequence = orders.Count + 1, CreatedAt = Now };
            repository.Add(order); return Task.FromResult(ServiceResult<CreatedOrderResponse>.Success(Created(order)));
        }, ct);
    }
    public async Task<ServiceResult<OrderResponse>> ChangeAsync(Guid id, string action, OrderChangeRequest request, CancellationToken ct)
    {
        if (await ServiceValidation.CheckAsync<OrderChangeRequest, OrderResponse>(request, changeValidator, ct) is { } invalid) return invalid;
        return await Counter(true, (session, orders) =>
        {
            var order = orders.SingleOrDefault(o => o.Id == id);
            if (order is null) return Task.FromResult(Fail<OrderResponse>(ErrorType.NotFound, "order.not_found"));
            if (order.Revision != request.ExpectedRevision) return Task.FromResult(Fail<OrderResponse>(ErrorType.Conflict, "STALE_ORDER"));
            var valid = action switch { "ready" => order.Status == "PREPARING", "undo-ready" => order.Status == "READY", "collect" => order.Status == "READY", "undo-collect" => order.Status == "COLLECTED" && order.CollectedAt.HasValue && Now < order.CollectedAt.Value + OrderPolicy.CollectionUndoWindow, "cancel" => order.Status is "PREPARING" or "READY", _ => false };
            if (!valid) return Task.FromResult(Fail<OrderResponse>(ErrorType.Conflict, "INVALID_TRANSITION"));
            switch (action)
            {
                case "ready": order.Status = "READY"; order.ReadyAt = Now; break;
                case "undo-ready": order.Status = "PREPARING"; order.ReadyAt = null; break;
                case "collect": order.Status = "COLLECTED"; order.CollectedAt = Now; break;
                case "undo-collect": order.Status = "READY"; order.CollectedAt = null; break;
                case "cancel": order.Status = "CANCELLED"; order.CancelledAt = Now; break;
            }
            order.Revision++; return Task.FromResult(ServiceResult<OrderResponse>.Success(Map(order)));
        }, ct);
    }
    public Task<ServiceResult<QrResponse>> QrAsync(Guid id, CancellationToken ct) => Counter(false, async (session, orders) =>
    {
        var order = orders.SingleOrDefault(o => o.Id == id);
        if (order is null) return Fail<QrResponse>(ErrorType.NotFound, "order.not_found");
        var url = Created(order).GuestUrl!;
        return ServiceResult<QrResponse>.Success(new(url, await qr.RenderAsync(url, ct)));
    }, ct);
    public async Task<ServiceResult<GuestResponse>> GuestAsync(string token, CancellationToken ct)
    {
        if (!context.IsPublicHost || !Valid(token)) return Fail<GuestResponse>(ErrorType.NotFound, "guest.invalid");
        await uow.BeginAsync(ct); var order = await repository.GuestAsync(Hash(token), ct);
        var session = order is null ? null : await repository.SessionByIdAsync(order.SessionId, ct);
        if (order is null || session is null || session.ExpiresAt <= Now) { await uow.RollbackAsync(ct); return Fail<GuestResponse>(ErrorType.NotFound, "guest.invalid"); }
        if (!await repository.BudgetAsync("guest:" + session.Id + ":" + order.Id, Window, 8000, ct)) { await uow.CommitAsync(ct); return Fail<GuestResponse>(ErrorType.Throttled, "demo.rate_limit"); }
        int? ahead = order.Status == "PREPARING" ? (await repository.OrdersAsync(session.Id, ct)).Count(o => o.Status == "PREPARING" && o.Sequence < order.Sequence) : null;
        await uow.CommitAsync(ct); return ServiceResult<GuestResponse>.Success(new(order.Id, order.Number, order.Status, order.Revision, "Layali Caf\u00e9", null, OrdersAhead: ahead));
    }
    private CreatedOrderResponse Created(DemoOrder o) => new(Map(o), $"{options.Value.PublicOrigin()}/demo/o/{GuestToken(context.Token!, o.Id)}");
    private static OrderResponse Map(DemoOrder o) => new(o.Id, o.SessionId, 1, o.Number, o.Status, o.Revision, o.Sequence, o.CreatedAt, o.ReadyAt, o.CollectedAt, o.CancelledAt);
}
