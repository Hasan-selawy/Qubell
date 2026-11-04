using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Qubell.Infrastructure.Context;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;

namespace Qubell.Infrastructure.Seed;

/// <summary>Creates the first admin when Admin__Email and Admin__Password are set and no admin exists.</summary>
public sealed class AdminBootstrapper(
    QubellDbContext db,
    UserManager<AppUser> users,
    IUserStore<AppUser> userStore,
    IConfiguration configuration,
    TimeProvider timeProvider)
{
    private const long BootstrapLock = 0x515542454C4C4144; // "QUBELLD A" truncated

    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        var email = configuration["Admin:Email"];
        var password = configuration["Admin:Password"];
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Admin bootstrap failed.");
        }

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({BootstrapLock})", cancellationToken);

            if (await db.Users.AnyAsync(user => user.Kind == AccountKind.Admin, cancellationToken))
            {
                await transaction.CommitAsync(cancellationToken);
                return;
            }

            var normalizedEmail = email.Trim();
            if (await users.FindByEmailAsync(normalizedEmail) is not null)
            {
                throw new InvalidOperationException("Admin bootstrap failed.");
            }

            var now = timeProvider.GetUtcNow();
            var user = new AppUser
            {
                Id = Guid.CreateVersion7(),
                UserName = Guid.CreateVersion7().ToString("N"),
                Email = normalizedEmail,
                EmailConfirmed = true,
                Kind = AccountKind.Admin,
                CreatedAt = now,
                UpdatedAt = now,
            };

            var createResult = await users.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                var codes = string.Join(", ", createResult.Errors.Select(error => error.Code));
                throw new InvalidOperationException(
                    string.IsNullOrEmpty(codes)
                        ? "Admin bootstrap failed."
                        : $"Admin bootstrap failed. ({codes})");
            }

            // Operator supplies this once through secrets; enrollment is never exposed over a public API.
            var authenticatorKey = configuration["Admin:AuthenticatorKey"];
            if (!string.IsNullOrEmpty(authenticatorKey))
            {
                if (authenticatorKey.Length != 32 || authenticatorKey.Any(c => c is not (>= 'A' and <= 'Z') and not (>= '2' and <= '7')) || userStore is not IUserAuthenticatorKeyStore<AppUser> keyStore)
                {
                    throw new InvalidOperationException("Admin authenticator bootstrap failed.");
                }
                await keyStore.SetAuthenticatorKeyAsync(user, authenticatorKey, cancellationToken);
                var enabled = await users.SetTwoFactorEnabledAsync(user, true);
                if (!enabled.Succeeded) { throw new InvalidOperationException("Admin authenticator bootstrap failed."); }
            }
            await transaction.CommitAsync(cancellationToken);
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            // Generic message; never include credentials. Preserve cause for diagnostics.
            throw new InvalidOperationException("Admin bootstrap failed.", ex);
        }
    }
}
