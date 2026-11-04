using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Qubell.Application.ApiModels.AuthDtos;
using Qubell.Application.Services.Abstractions;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;
using Qubell.Infrastructure.Repositories.Abstractions;
using Qubell.Infrastructure.UnitOfWork.Abstractions;
using Qubell.Shared.Common;
using Qubell.Shared.Utilities;
namespace Qubell.Application.Services;

public sealed class AuthService(IAccountRepository accounts, IUnitOfWork uow, ICurrentTenant tenant,
    ICurrentUser current, ICookieSession cookies, IPasswordHasher<AppUser> passwords, UserManager<AppUser> users,
    IValidator<LoginRequest> loginValidator, IValidator<TwoFactorRequest> factorValidator, TimeProvider clock, IRestaurantRepository restaurantRepository) : IAuthService
{
    public async Task<ServiceResult<LoginResponse>> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        if (await ServiceValidation.CheckAsync<LoginRequest, LoginResponse>(request, loginValidator, ct) is { } invalid) { return invalid; }
        return await LoginCoreAsync(request.Identifier, request.Password, null, ct);
    }
    public async Task<ServiceResult<LoginResponse>> VerifyAsync(TwoFactorRequest request, CancellationToken ct)
    {
        if (await ServiceValidation.CheckAsync<TwoFactorRequest, LoginResponse>(request, factorValidator, ct) is { } invalid) { return invalid; }
        return await LoginCoreAsync(request.Identifier, request.Password, request.Code, ct);
    }
    private async Task<ServiceResult<LoginResponse>> LoginCoreAsync(string identifier, string password, string? code, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        await uow.BeginAsync(ct);
        var keys = new[] { Convert.ToHexStringLower(Sha256.Hash("identifier:" + tenant.RestaurantId + ":" + identifier.Trim().ToUpperInvariant())), Convert.ToHexStringLower(Sha256.Hash("ip:" + current.IpAddress)) }.Order(StringComparer.Ordinal).ToArray();
        var throttles = new List<LoginThrottle>();
        foreach (var key in keys)
        {
            await accounts.LockThrottleAsync(key, ct);
            var throttle = await accounts.ThrottleAsync(key, ct);
            if (throttle is null) { throttle = new LoginThrottle { Key = key, WindowStartedAt = now }; accounts.AddThrottle(throttle); }
            if (throttle.LockedUntil > now) { await uow.RollbackAsync(ct); return ServiceResult<LoginResponse>.Fail(ErrorType.Throttled, "auth.throttled", "Try again later."); }
            if (now >= throttle.WindowStartedAt.AddMinutes(15)) { throttle.Failures = 0; throttle.LockedUntil = null; throttle.WindowStartedAt = now; }
            throttles.Add(throttle);
        }
        var name = identifier.Trim().ToUpperInvariant();
        var user = await accounts.FindAsync(name, ct);
        if (tenant.RestaurantId is { } restaurantId)
        {
            // Short branch names are always resolved inside the current restaurant.
            if (user is null || user.Kind == AccountKind.Branch) { user = await accounts.FindAsync(await ScopedBranchNameAsync(identifier, restaurantId, ct), ct); }
        }
        bool matches;
        if (user?.PasswordHash is { } hash) { matches = passwords.VerifyHashedPassword(user, hash, password) != PasswordVerificationResult.Failed; }
        else { passwords.HashPassword(new AppUser(), "unknown-account-password-work"); matches = false; }
        var branch = user is not null && tenant.RestaurantId is { } rid ? await accounts.BranchAsync(user.Id, rid, ct) : null;
        bool allowed = user is not null && user.DisabledAt is null && (user.LockoutEnd is null || user.LockoutEnd <= now) && (tenant.IsAdminHost
            ? user.Kind == AccountKind.Admin
            : tenant.RestaurantId is { } r && (user.Kind == AccountKind.Owner && await accounts.BelongsAsync(user.Id, r, ct) || user.Kind == AccountKind.Branch && branch is not null));
        if (matches && allowed && user!.Kind == AccountKind.Admin)
        {
            if (!user.TwoFactorEnabled) { matches = false; }
            else if (code is null) { await uow.RollbackAsync(ct); return ServiceResult<LoginResponse>.Success(new(true, null)); }
            else { matches = await users.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, code); }
        }
        if (!matches || !allowed)
        {
            foreach (var throttle in throttles) { throttle.Failures++; if (throttle.Failures >= 5) { throttle.LockedUntil = now.AddMinutes(15); } }
            if (user is not null) { user.AccessFailedCount++; if (user.AccessFailedCount >= 5) { user.LockoutEnd = now.AddMinutes(15); } }
            await uow.CommitAsync(ct);
            return ServiceResult<LoginResponse>.Fail(ErrorType.Unauthenticated, "auth.invalid_login", "Invalid login.");
        }
        foreach (var throttle in throttles) { throttle.Failures = 0; throttle.LockedUntil = null; }
        user!.AccessFailedCount = 0;
        var session = new UserSession { Id = Guid.CreateVersion7(), UserId = user.Id, LastSeenAt = now, ExpiresAt = now + (user.Kind switch { AccountKind.Branch => TimeSpan.FromDays(30), AccountKind.Owner => TimeSpan.FromDays(7), _ => TimeSpan.FromHours(8) }) };
        accounts.AddSession(session);
        await uow.CommitAsync(ct);
        await cookies.SignInAsync(session.Id, session.ExpiresAt, ct);
        return ServiceResult<LoginResponse>.Success(new(false, new(user.Id, user.Kind.ToString(), user.DisplayName, branch?.BranchId)));
    }
    private async Task<string> ScopedBranchNameAsync(string identifier, Guid restaurantId, CancellationToken ct)
    {
        var slug = await restaurantRepository.FindAsync(restaurantId, false, ct);
        var value = identifier.Trim();
        return (value.StartsWith(slug?.Slug + ".", StringComparison.OrdinalIgnoreCase) ? value : $"{slug?.Slug}.{value}").ToUpperInvariant();
    }
    public async Task<SessionResponse?> ValidateSessionAsync(Guid sessionId, CancellationToken ct)
    {
        var session = await accounts.SessionAsync(sessionId, ct);
        if (session is null || session.RevokedAt is not null || session.ExpiresAt <= clock.GetUtcNow()) { return null; }
        var user = await accounts.FindAsync(session.UserId, ct);
        if (user is null || user.DisabledAt is not null) { return null; }
        Guid? branchId = null;
        if (tenant.IsAdminHost) { if (user.Kind != AccountKind.Admin || !user.TwoFactorEnabled) { return null; } }
        else if (tenant.RestaurantId is { } rid)
        {
            if (user.Kind == AccountKind.Owner) { if (!await accounts.BelongsAsync(user.Id, rid, ct)) { return null; } }
            else if (user.Kind == AccountKind.Branch) { var branch = await accounts.BranchAsync(user.Id, rid, ct); if (branch is null) { return null; } branchId = branch.BranchId; }
            else { return null; }
        }
        else { return null; }
        return new(session.Id, user.Id, user.Kind.ToString(), branchId, session.ExpiresAt);
    }
    public async Task<ServiceResult<bool>> LogoutAsync(CancellationToken ct)
    {
        if (current.SessionId is { } id && await accounts.SessionAsync(id, ct) is { } session) { session.RevokedAt = clock.GetUtcNow(); await uow.CommitAsync(ct); }
        await cookies.SignOutAsync(ct);
        return ServiceResult<bool>.Success(true);
    }
    public async Task<ServiceResult<AccountResponse>> MeAsync(CancellationToken ct)
    {
        if (current.UserId is not { } id || await accounts.FindAsync(id, ct) is not { } user) { return ServiceResult<AccountResponse>.Fail(ErrorType.Unauthenticated, "auth.required", "Sign in."); }
        return ServiceResult<AccountResponse>.Success(new(user.Id, user.Kind.ToString(), user.DisplayName, current.BranchId));
    }
}
