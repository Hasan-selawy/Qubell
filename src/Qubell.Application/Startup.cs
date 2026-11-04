using Qubell.Infrastructure;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Qubell.Application.Options;
namespace Qubell.Application;
public static class Startup
{
    public static IServiceCollection AddApplicationLayer(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddInfrastructureLayer(configuration);
        services.AddOptions<AppOptions>().Bind(configuration.GetSection("App"))
            .Validate(o => Uri.CheckHostName(o.RootDomain) == UriHostNameType.Dns && !o.RootDomain.Contains(':') && o.RootDomain.Contains('.'), "App:RootDomain must be a DNS domain.").ValidateOnStart();
        services.AddValidatorsFromAssemblyContaining<AppOptions>();
        return services;
    }
}

