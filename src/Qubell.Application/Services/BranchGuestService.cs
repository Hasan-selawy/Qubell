using FluentValidation;
using Microsoft.Extensions.Options;
using Qubell.Application.ApiModels.GuestDtos;
using Qubell.Application.ApiModels.OrderDtos;
using Qubell.Application.Options;
using Qubell.Application.Services.Abstractions;
using Qubell.Application.Validators;
using Qubell.Infrastructure.Integrations.Qr.Abstractions;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Repositories.Abstractions;
using Qubell.Infrastructure.UnitOfWork.Abstractions;
using Qubell.Shared.Common;
using Qubell.Shared.Utilities;
namespace Qubell.Application.Services;

public sealed class BranchGuestService(IBranchRepository branches, IRestaurantRepository restaurants,
    IOrderRepository orders, IAccountRepository accounts, IUnitOfWork uow, ICurrentTenant tenant,
    ICurrentUser current, IValidator<BranchLookupRequest> lookupValidator, IValidator<BranchAccessRequest> accessValidator,
    IOptions<AppOptions> app, IQrRenderer qr, TimeProvider clock) : IBranchGuestService
{
    public async Task<ServiceResult<IReadOnlyList<Qubell.Application.ApiModels.BranchDtos.BranchResponse>>> ListAsync(Guid restaurantId, CancellationToken ct)
    {
        var validator = new FluentValidation.InlineValidator<Guid>();
        validator.RuleFor(id => id).NotEmpty();
        if (await ServiceValidation.CheckAsync<Guid, IReadOnlyList<Qubell.Application.ApiModels.BranchDtos.BranchResponse>>(restaurantId, validator, ct) is { } invalid) { return invalid; }
        if (!tenant.IsAdminHost || current.Kind != "Admin") { return Missing<IReadOnlyList<Qubell.Application.ApiModels.BranchDtos.BranchResponse>>(); }
        return ServiceResult<IReadOnlyList<Qubell.Application.ApiModels.BranchDtos.BranchResponse>>.Success((await branches.ListAsync(restaurantId, ct, true)).Select(Qubell.Application.Mappers.RestaurantMapper.Map).ToArray());
    }
    public async Task<ServiceResult<BranchGuestResponse>> GetAsync(Guid id, CancellationToken ct)
    {
        var request = new BranchAccessRequest(tenant.RestaurantId ?? Guid.Empty, id);
        if (await ServiceValidation.CheckAsync<BranchAccessRequest, BranchGuestResponse>(request, accessValidator, ct) is { } invalid) { return invalid; }
        if (await branches.FindAsync(request.RestaurantId, id, false, ct) is not { ArchivedAt: null } branch ||
            await restaurants.FindAsync(request.RestaurantId, false, ct) is not { ArchivedAt: null } restaurant) { return Missing<BranchGuestResponse>(); }
        return ServiceResult<BranchGuestResponse>.Success(new(restaurant.Name, branch.Name));
    }
    public async Task<ServiceResult<BranchLookupResponse>> LookupAsync(BranchLookupRequest request, CancellationToken ct)
    {
        if (await ServiceValidation.CheckAsync<BranchLookupRequest, BranchLookupResponse>(request, lookupValidator, ct) is { } invalid) { return invalid; }
        if (tenant.RestaurantId is not { } rid) { return Missing<BranchLookupResponse>(); }
        return await ClaimAsync(rid, request.BranchId, BranchLookupRequestValidator.Normalize(request.Number)!.Value, ct);
    }
    public async Task<ServiceResult<BranchLookupResponse>> LatestAsync(Guid branchId, CancellationToken ct)
    {
        if (tenant.RestaurantId is not { } rid) { return Missing<BranchLookupResponse>(); }
        var request = new BranchAccessRequest(rid, branchId);
        if (await ServiceValidation.CheckAsync<BranchAccessRequest, BranchLookupResponse>(request, accessValidator, ct) is { } invalid) { return invalid; }
        return await ClaimAsync(rid, branchId, null, ct);
    }
    private async Task<ServiceResult<BranchLookupResponse>> ClaimAsync(Guid rid, Guid branchId, int? number, CancellationToken ct)
    {
        // Count every attempt, including successful claims, in durable buckets outside the claim transaction.
        if (!await AllowLookupAsync(rid, branchId, ct)) { return ServiceResult<BranchLookupResponse>.Fail(ErrorType.Throttled, "lookup.throttled", "Try again in a minute."); }
        await uow.BeginAsync(ct);
        try
        {
            if (await orders.LockCounterAsync(rid, branchId, ct) is not { } counter ||
                await restaurants.FindAsync(rid, false, ct) is not { ArchivedAt: null } restaurant)
            { await uow.RollbackAsync(ct); return Missing<BranchLookupResponse>(); }

            var now = clock.GetUtcNow();
            var order = number is { } receipt
                ? await orders.LookupAsync(rid, branchId, counter.Run, receipt, ct)
                : await orders.LatestUnclaimedAsync(rid, branchId, counter.Run, now.AddMinutes(-3), ct);
            if (order is null) { await uow.RollbackAsync(ct); return Missing<BranchLookupResponse>(); }

            order.BranchClaimedAt ??= now;
            var token = SecureToken.Create();
            orders.AddLink(new GuestLink { Id = Guid.CreateVersion7(), OrderId = order.Id, TokenHash = Sha256.Hash(token), ExpiresAt = now.AddHours(24) });
            await uow.CommitAsync(ct);
            return ServiceResult<BranchLookupResponse>.Success(new($"{app.Value.PublicOrigin(restaurant.Slug)}/o/{token}"));
        }
        catch { await uow.RollbackAsync(ct); throw; }
    }
    private async Task<bool> AllowLookupAsync(Guid rid, Guid bid, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var buckets = new[] { (Name: $"lookup:branch:{rid}:{bid}", Limit: 1200), (Name: $"lookup:ip:{current.IpAddress}", Limit: string.IsNullOrEmpty(current.IpAddress) ? 1200 : 120) };
        await uow.BeginAsync(ct);
        try
        {
            foreach (var bucket in buckets.OrderBy(b => b.Name, StringComparer.Ordinal))
            {
                var key = Convert.ToHexStringLower(Sha256.Hash(bucket.Name));
                await accounts.LockThrottleAsync(key, ct);
                var throttle = await accounts.ThrottleAsync(key, ct);
                if (throttle is null) { throttle = new LoginThrottle { Key = key, WindowStartedAt = now }; accounts.AddThrottle(throttle); }
                if (throttle.LockedUntil > now) { await uow.RollbackAsync(ct); return false; }
                if (now >= throttle.WindowStartedAt.AddMinutes(5)) { throttle.Failures = 0; throttle.WindowStartedAt = now; }
                throttle.Failures++;
                if (throttle.Failures > bucket.Limit) { throttle.LockedUntil = now.AddMinutes(1); await uow.CommitAsync(ct); return false; }
            }
            await uow.CommitAsync(ct); return true;
        }
        catch { await uow.RollbackAsync(ct); throw; }
    }
    public async Task<ServiceResult<QrResponse>> QrAsync(BranchAccessRequest request, CancellationToken ct)
    {
        if (await ServiceValidation.CheckAsync<BranchAccessRequest, QrResponse>(request, accessValidator, ct) is { } invalid) { return invalid; }
        var allowed = tenant.IsAdminHost && current.Kind == "Admin" || tenant.RestaurantId == request.RestaurantId &&
            (current.Kind == "Owner" && current.UserId is { } uid && await accounts.BelongsAsync(uid, request.RestaurantId, ct) || current.Kind == "Branch" && current.BranchId == request.BranchId);
        if (!allowed || await branches.FindAsync(request.RestaurantId, request.BranchId, tenant.IsAdminHost, ct) is not { ArchivedAt: null } ||
            await restaurants.FindAsync(request.RestaurantId, tenant.IsAdminHost, ct) is not { ArchivedAt: null } restaurant) { return Missing<QrResponse>(); }
        var url = $"{app.Value.PublicOrigin(restaurant.Slug)}/b/{request.BranchId}";
        return ServiceResult<QrResponse>.Success(new(url, await qr.RenderAsync(url, ct)));
    }
    private static ServiceResult<T> Missing<T>() => ServiceResult<T>.Fail(ErrorType.NotFound, "guest.not_found", "Not found. Ask the counter for help.");
}
