using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Qubell.Infrastructure.Abstractions;
using Qubell.Infrastructure.Context;
using Qubell.Infrastructure.Identity;
using Qubell.Infrastructure.Integrations.WebPush;
using Qubell.Infrastructure.Integrations.WebPush.Abstractions;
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
        services.AddOptions<WebPushVapidOptions>().Bind(configuration.GetSection("WebPush"));

        services.AddDbContext<QubellDbContext>((sp, options) =>
        {
            var settings = sp.GetRequiredService<IConfiguration>();
            var connectionString = settings.GetConnectionString("Qubell") ?? settings.GetConnectionString("QubellMigrations");
            options
                .UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(sp.GetRequiredService<AuditFieldsInterceptor>());
        });

        services.AddScoped<Repositories.Abstractions.IDemoRepository, Repositories.DemoRepository>();
        services.AddScoped<UnitOfWork.Abstractions.IUnitOfWork, UnitOfWork.UnitOfWork>();
        services.AddScoped<Repositories.Abstractions.IAccountRepository, Repositories.AccountRepository>();
        services.AddScoped<Repositories.Abstractions.IRestaurantRepository, Repositories.RestaurantRepository>();
        services.AddScoped<Repositories.Abstractions.IBranchRepository, Repositories.BranchRepository>();
        services.AddScoped<Integrations.Images.Abstractions.IImageNormalizer, Integrations.Images.SkiaImageNormalizer>();
        services.AddScoped<Repositories.Abstractions.IOrderRepository, Repositories.OrderRepository>();
        services.AddScoped<Integrations.Qr.Abstractions.IQrRenderer, Integrations.Qr.QrCoderRenderer>();
        services.AddScoped<Repositories.Abstractions.IGuestLinkRepository, Repositories.GuestLinkRepository>();
        services.AddScoped<Repositories.Abstractions.IPushSubscriptionRepository, Repositories.PushSubscriptionRepository>();
        services.AddScoped<Repositories.Abstractions.IOutboxRepository, Repositories.OutboxRepository>();
        services.AddScoped<Repositories.Abstractions.ICleanupRepository, Repositories.CleanupRepository>();
        services.AddScoped<Repositories.Abstractions.IReportRepository, Repositories.ReportRepository>();
        services.AddHttpClient<IWebPushSender, WebPushSender>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(10);
        }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        services.AddQubellIdentity();
        services.AddScoped<AdminBootstrapper>();

        return services;
    }
}
