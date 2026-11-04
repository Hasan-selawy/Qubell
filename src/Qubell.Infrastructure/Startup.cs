using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Qubell.Infrastructure.Abstractions;
using Qubell.Infrastructure.Context;
using Qubell.Infrastructure.Identity;
using Qubell.Infrastructure.Interceptors;
using Qubell.Infrastructure.Seed;

namespace Qubell.Infrastructure;

public static class Startup
{
    public static IServiceCollection AddInfrastructureLayer(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ICurrentTenant, NullCurrentTenant>();
        services.AddSingleton<AuditFieldsInterceptor>();

        var connectionString = configuration.GetConnectionString("Qubell")
            ?? configuration.GetConnectionString("QubellMigrations");

        services.AddDbContext<QubellDbContext>((sp, options) =>
        {
            options
                .UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(sp.GetRequiredService<AuditFieldsInterceptor>());
        });

        services.AddScoped<UnitOfWork.Abstractions.IUnitOfWork, UnitOfWork.UnitOfWork>();
        services.AddQubellIdentity();
        services.AddScoped<AdminBootstrapper>();

        return services;
    }
}
