using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Qubell.Application.Options;
using Qubell.Infrastructure;

namespace Qubell.Application;

public static class Startup
{
    // Workers use no HTTP identity, cookies or tenant adapter. Register only their actual services.
    public static IServiceCollection AddWorkerLayer(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddInfrastructureLayer(configuration);
        services.AddOptions<AppOptions>().Bind(configuration.GetSection("App"));
        services.AddOptions<PushOptions>().Bind(configuration.GetSection("WebPush"));
        services.AddOptions<CleanupOptions>().Bind(configuration.GetSection("Cleanup"));
        services.AddScoped<Services.Abstractions.IOutboxDispatchService, Services.OutboxDispatchService>();
        services.AddScoped<Services.Abstractions.ICleanupService, Services.CleanupService>();
        return services;
    }
    public static IServiceCollection AddApplicationLayer(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddInfrastructureLayer(configuration);
        services.AddOptions<AppOptions>().Bind(configuration.GetSection("App"))
            .Validate(o => Uri.CheckHostName(o.RootDomain) == UriHostNameType.Dns && !o.RootDomain.Contains(':') && o.RootDomain.Contains('.'), "App:RootDomain must be a DNS domain.").Validate(o => o.PublicHttpsPort is >= 0 and <= 65535, "App:PublicHttpsPort must be a valid TCP port.").ValidateOnStart();
        services.AddOptions<PushOptions>().Bind(configuration.GetSection("WebPush"));
        services.AddOptions<CleanupOptions>().Bind(configuration.GetSection("Cleanup"));
        services.AddValidatorsFromAssemblyContaining<AppOptions>();
        services.AddScoped<Services.Abstractions.IDemoService, Services.DemoService>();
        services.AddScoped<Services.Abstractions.IAuthService, Services.AuthService>();
        services.AddScoped<Services.Abstractions.IAdminService, Services.AdminService>();
        services.AddScoped<Services.Abstractions.IRestaurantService, Services.RestaurantService>();
        services.AddScoped<Services.Abstractions.IBranchService, Services.BranchService>();
        services.AddScoped<Services.Abstractions.IOrderService, Services.OrderService>();
        services.AddScoped<Services.Abstractions.IOrderQueryService, Services.OrderQueryService>();
        services.AddScoped<Services.Abstractions.IBranchGuestService, Services.BranchGuestService>();
        services.AddScoped<Services.GuestService>();
        services.AddScoped<Services.Abstractions.IGuestService>(sp => sp.GetRequiredService<Services.GuestService>());
        services.AddScoped<Services.Abstractions.IPushSubscriptionService, Services.PushSubscriptionService>();
        services.AddScoped<Services.Abstractions.IReportService, Services.ReportService>();
        services.AddScoped<Services.Abstractions.IOutboxDispatchService, Services.OutboxDispatchService>();
        services.AddScoped<Services.Abstractions.ICleanupService, Services.CleanupService>();
        return services;
    }
}
