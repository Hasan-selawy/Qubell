using Microsoft.Extensions.DependencyInjection;

namespace Qubell.Application;

public static class Startup
{
    public static IServiceCollection AddApplicationLayer(this IServiceCollection services) => services;
}
