using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Qubell.Application.ApiModels.AdminDtos;
using Qubell.Application.Services.Abstractions;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;
using Qubell.Infrastructure.Repositories.Abstractions;
using Qubell.Infrastructure.UnitOfWork.Abstractions;
using Qubell.Shared.Common;
namespace Qubell.Application.Services;

public sealed class AdminService(IAccountRepository accounts, IUnitOfWork uow, ICurrentUser current,
    ICurrentTenant tenant, IPasswordHasher<AppUser> passwords, IValidator<CreateOwnerRequest> createValidator,
    IValidator<PasswordRequest> passwordValidator, TimeProvider clock) : IAdminService
{
    private bool Allowed => current.Kind == "Admin" && tenant.IsAdminHost;
    public async Task<ServiceResult<IReadOnlyList<OwnerResponse>>> ListOwnersAsync(CancellationToken ct)
    {
        if (!Allowed) { return ServiceResult<IReadOnlyList<OwnerResponse>>.Fail(ErrorType.Forbidden, "auth.forbidden", "Access denied."); }
        return ServiceResult<IReadOnlyList<OwnerResponse>>.Success((await accounts.ListOwnersAsync(ct)).Select(u => new OwnerResponse(u.Id, u.UserName, u.DisplayName, u.DisabledAt is not null)).ToArray());
    }
    public async Task<ServiceResult<OwnerResponse>> CreateOwnerAsync(CreateOwnerRequest request, CancellationToken ct)
    {
        if (!Allowed) { return ServiceResult<OwnerResponse>.Fail(ErrorType.Forbidden, "auth.forbidden", "Access denied."); }
        if (await ServiceValidation.CheckAsync<CreateOwnerRequest, OwnerResponse>(request, createValidator, ct) is { } invalid) { return invalid; }
        if (await accounts.FindAsync(request.Login.ToUpperInvariant(), ct) is not null) { return ServiceResult<OwnerResponse>.Fail(ErrorType.Conflict, "account.login_taken", "Login unavailable."); }
        var user = new AppUser { Id = Guid.CreateVersion7(), Kind = AccountKind.Owner, UserName = request.Login, NormalizedUserName = request.Login.ToUpperInvariant(), DisplayName = request.Name, SecurityStamp = Guid.NewGuid().ToString(), ConcurrencyStamp = Guid.NewGuid().ToString(), CreatedAt = clock.GetUtcNow(), UpdatedAt = clock.GetUtcNow() };
        user.PasswordHash = passwords.HashPassword(user, request.Password);
        accounts.Add(user);
        Audit("owner.create", user.Id);
        await uow.CommitAsync(ct);
        return ServiceResult<OwnerResponse>.Success(new(user.Id, user.UserName, user.DisplayName, false));
    }
    public async Task<ServiceResult<bool>> ResetOwnerAsync(Guid id, PasswordRequest request, CancellationToken ct)
    {
        if (!Allowed) { return ServiceResult<bool>.Fail(ErrorType.Forbidden, "auth.forbidden", "Access denied."); }
        if (await ServiceValidation.CheckAsync<PasswordRequest, bool>(request, passwordValidator, ct) is { } invalid) { return invalid; }
        await uow.BeginAsync(ct);
        if (await accounts.FindAsync(id, ct) is not { Kind: AccountKind.Owner } user) { await uow.RollbackAsync(ct); return ServiceResult<bool>.Fail(ErrorType.NotFound, "account.not_found", "Not found."); }
        user.PasswordHash = passwords.HashPassword(user, request.Password); user.SecurityStamp = Guid.NewGuid().ToString();
        await accounts.RevokeAsync(id, clock.GetUtcNow(), ct);
        Audit("owner.reset_password", id);
        await uow.CommitAsync(ct);
        return ServiceResult<bool>.Success(true);
    }
    public async Task<ServiceResult<bool>> DisableOwnerAsync(Guid id, CancellationToken ct)
    {
        if (!Allowed) { return ServiceResult<bool>.Fail(ErrorType.Forbidden, "auth.forbidden", "Access denied."); }
        await uow.BeginAsync(ct);
        if (await accounts.FindAsync(id, ct) is not { Kind: AccountKind.Owner } user) { await uow.RollbackAsync(ct); return ServiceResult<bool>.Fail(ErrorType.NotFound, "account.not_found", "Not found."); }
        user.DisabledAt = clock.GetUtcNow();
        await accounts.RevokeAsync(id, clock.GetUtcNow(), ct);
        Audit("owner.disable", id);
        await uow.CommitAsync(ct);
        return ServiceResult<bool>.Success(true);
    }
    private void Audit(string action, Guid id) => accounts.Audit(new AdminAuditLog { ActorUserId = current.UserId!.Value, Action = action, EntityType = "owner", EntityId = id, CreatedAt = clock.GetUtcNow() });
}
