using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Qubell.Application.Options;
using Qubell.Infrastructure;

namespace Qubell.Application;

public static class Startup
{
    public static IServiceCollection AddApplicationLayer(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddInfrastructureLayer(configuration);
        services.AddOptions<AppOptions>().Bind(configuration.GetSection("App"))
            .Validate(o => Uri.CheckHostName(o.RootDomain) == UriHostNameType.Dns && !o.RootDomain.Contains(':') && o.RootDomain.Contains('.'), "App:RootDomain must be a DNS domain.").ValidateOnStart();
        services.AddOptions<PushOptions>().Bind(configuration.GetSection("WebPush"));
        services.AddOptions<CleanupOptions>().Bind(configuration.GetSection("Cleanup"));
        services.AddValidatorsFromAssemblyContaining<AppOptions>();
        services.AddScoped<Services.Abstractions.IAuthService, Services.AuthService>();
        services.AddScoped<Services.Abstractions.IAdminService, Services.AdminService>();
        services.AddScoped<Services.Abstractions.IRestaurantService, Services.RestaurantService>();
        services.AddScoped<Services.Abstractions.IBranchService, Services.BranchService>();
        services.AddScoped<Services.Abstractions.IOrderService, Services.OrderService>();
        services.AddScoped<Services.Abstractions.IOrderQueryService, Services.OrderQueryService>();
        services.AddScoped<Services.GuestService>();
        services.AddScoped<Services.Abstractions.IGuestService>(sp => sp.GetRequiredService<Services.GuestService>());
        services.AddScoped<Services.Abstractions.IPushSubscriptionService, Services.PushSubscriptionService>();
        services.AddScoped<Services.Abstractions.IReportService, Services.ReportService>();
        services.AddScoped<Services.Abstractions.IOutboxDispatchService, Services.OutboxDispatchService>();
        services.AddScoped<Services.Abstractions.ICleanupService, Services.CleanupService>();
        return services;
    }
}
