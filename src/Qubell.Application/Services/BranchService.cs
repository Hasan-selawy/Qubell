using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Qubell.Application.ApiModels.AdminDtos;
using Qubell.Application.ApiModels.BranchDtos;
using Qubell.Application.Mappers;
using Qubell.Application.Options;
using Qubell.Application.Services.Abstractions;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;
using Qubell.Infrastructure.Repositories.Abstractions;
using Qubell.Infrastructure.UnitOfWork.Abstractions;
using Qubell.Shared.Common;
namespace Qubell.Application.Services;

public sealed class BranchService(IBranchRepository branches, IRestaurantRepository restaurants, IAccountRepository accounts,
    IUnitOfWork uow, ICurrentUser current, ICurrentTenant tenant, IPasswordHasher<AppUser> passwords,
    IValidator<BranchRequest> createValidator, IValidator<PasswordRequest> passwordValidator, IValidator<ReviewUrlRequest> reviewValidator, TimeProvider clock) : IBranchService
{
    private bool Admin => tenant.IsAdminHost && current.Kind == "Admin";
    private async Task<bool> AllowedAsync(Guid rid, CancellationToken ct) => Admin || current.Kind == "Owner" && tenant.RestaurantId == rid && current.UserId is { } uid && await accounts.BelongsAsync(uid, rid, ct);
    public async Task<ServiceResult<IReadOnlyList<BranchResponse>>> ListAsync(CancellationToken ct)
    {
        if (tenant.RestaurantId is not { } rid || !await AllowedAsync(rid, ct)) { return ServiceResult<IReadOnlyList<BranchResponse>>.Fail(ErrorType.Forbidden, "auth.forbidden", "Access denied."); }
        return ServiceResult<IReadOnlyList<BranchResponse>>.Success((await branches.ListAsync(rid, ct)).Select(RestaurantMapper.Map).ToArray());
    }
    public async Task<ServiceResult<BranchResponse>> CreateAsync(BranchRequest request, CancellationToken ct)
    {
        if (!Admin) { return Denied(); }
        if (await ServiceValidation.CheckAsync<BranchRequest, BranchResponse>(request, createValidator, ct) is { } invalid) { return invalid; }
        if (await restaurants.FindAsync(request.RestaurantId, true, ct) is not { ArchivedAt: null } restaurant) { return Missing(); }
        var name = $"{restaurant.Slug}.{request.Login}";
        if (await accounts.FindAsync(name.ToUpperInvariant(), ct) is not null) { return ServiceResult<BranchResponse>.Fail(ErrorType.Conflict, "branch.login_taken", "Login unavailable."); }
        var user = new AppUser { Id = Guid.CreateVersion7(), Kind = AccountKind.Branch, UserName = name, NormalizedUserName = name.ToUpperInvariant(), SecurityStamp = Guid.NewGuid().ToString(), ConcurrencyStamp = Guid.NewGuid().ToString() };
        user.PasswordHash = passwords.HashPassword(user, request.Password); accounts.Add(user);
        var branch = new Branch { Id = Guid.CreateVersion7(), RestaurantId = restaurant.Id, Name = request.Name }; branches.Add(branch);
        branches.AddAccount(new BranchAccount { BranchId = branch.Id, RestaurantId = restaurant.Id, UserId = user.Id, LoginName = request.Login, PasswordRotatedAt = clock.GetUtcNow() });
        branches.AddCounter(new BranchCounter { BranchId = branch.Id }); Audit("branch.create", branch.Id);
        await uow.CommitAsync(ct); return ServiceResult<BranchResponse>.Success(RestaurantMapper.Map(branch));
    }
    public async Task<ServiceResult<BranchResponse>> ArchiveAsync(Guid restaurantId, Guid id, bool archive, CancellationToken ct)
    {
        if (!Admin) { return Denied(); }
        await uow.BeginAsync(ct); await branches.LockAsync(restaurantId, id, ct);
        var branch = await branches.FindAsync(restaurantId, id, true, ct);
        if (branch is null) { await uow.RollbackAsync(ct); return Missing(); }
        if (archive && await branches.HasBlockersAsync(restaurantId, id, clock.GetUtcNow() - OrderPolicy.CollectionUndoWindow, ct)) { await uow.RollbackAsync(ct); return ServiceResult<BranchResponse>.Fail(ErrorType.Conflict, "branch.archive_blocked", "Clear active and undoable orders first."); }
        branch.ArchivedAt = archive ? clock.GetUtcNow() : null;
        if (archive && await branches.AccountAsync(restaurantId, id, true, ct) is { } account) { await accounts.RevokeAsync(account.UserId, clock.GetUtcNow(), ct); }
        Audit(archive ? "branch.archive" : "branch.restore", id);
        await uow.CommitAsync(ct); return ServiceResult<BranchResponse>.Success(RestaurantMapper.Map(branch));
    }
    public async Task<ServiceResult<bool>> ResetAsync(Guid restaurantId, Guid id, PasswordRequest request, CancellationToken ct)
    {
        if (!await AllowedAsync(restaurantId, ct)) { return ServiceResult<bool>.Fail(ErrorType.NotFound, "branch.not_found", "Not found."); }
        if (await ServiceValidation.CheckAsync<PasswordRequest, bool>(request, passwordValidator, ct) is { } invalid) { return invalid; }
        await uow.BeginAsync(ct);
        if (await branches.AccountAsync(restaurantId, id, Admin, ct) is not { } account || await accounts.FindAsync(account.UserId, ct) is not { } user) { await uow.RollbackAsync(ct); return ServiceResult<bool>.Fail(ErrorType.NotFound, "branch.not_found", "Not found."); }
        user.PasswordHash = passwords.HashPassword(user, request.Password); user.SecurityStamp = Guid.NewGuid().ToString(); account.PasswordRotatedAt = clock.GetUtcNow();
        await accounts.RevokeAsync(user.Id, clock.GetUtcNow(), ct); if (Admin) { Audit("branch.reset_password", id); }
        await uow.CommitAsync(ct); return ServiceResult<bool>.Success(true);
    }
    public Task<ServiceResult<bool>> ResetOwnedAsync(Guid id, PasswordRequest request, CancellationToken ct) => ResetAsync(tenant.RestaurantId ?? Guid.Empty, id, request, ct);
    public async Task<ServiceResult<BranchResponse>> ReviewAsync(Guid id, ReviewUrlRequest request, CancellationToken ct)
    {
        if (tenant.RestaurantId is not { } rid || !await AllowedAsync(rid, ct)) { return Missing(); }
        if (await ServiceValidation.CheckAsync<ReviewUrlRequest, BranchResponse>(request, reviewValidator, ct) is { } invalid) { return invalid; }
        if (await branches.FindAsync(rid, id, false, ct) is not { } branch) { return Missing(); }
        branch.ReviewUrl = request.ReviewUrl;
        // Older clients only send the review URL. An empty social URL explicitly clears it.
        if (request.SocialUrl is { } socialUrl) { branch.SocialUrl = socialUrl.Length == 0 ? null : socialUrl; }
        await uow.CommitAsync(ct);
        return ServiceResult<BranchResponse>.Success(RestaurantMapper.Map(branch));
    }
    private void Audit(string action, Guid id) => accounts.Audit(new AdminAuditLog { ActorUserId = current.UserId!.Value, Action = action, EntityType = "branch", EntityId = id, CreatedAt = clock.GetUtcNow() });
    private static ServiceResult<BranchResponse> Missing() => ServiceResult<BranchResponse>.Fail(ErrorType.NotFound, "branch.not_found", "Not found.");
    private static ServiceResult<BranchResponse> Denied() => ServiceResult<BranchResponse>.Fail(ErrorType.Forbidden, "auth.forbidden", "Access denied.");
}
