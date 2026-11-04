using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Qubell.Infrastructure.Context;
using Qubell.Infrastructure.Models;

namespace Qubell.Infrastructure.Identity;

public static class IdentitySetup
{
    public static IdentityBuilder AddQubellIdentity(this IServiceCollection services)
    {
        // Identity token providers are also resolved by the standalone Migrator.
        services.AddDataProtection();
        return services
            .AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = false;
                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<QubellDbContext>()
            .AddDefaultTokenProviders();
    }
}
