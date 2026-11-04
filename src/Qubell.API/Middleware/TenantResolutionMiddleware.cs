using Microsoft.Extensions.Options;
using Qubell.API.Services;
using Qubell.Application.Options;
using Qubell.Infrastructure.Repositories.Abstractions;
using Qubell.Shared.Common;
using Qubell.Shared.Constants;
using Qubell.Shared.Utilities;
namespace Qubell.API.Middleware;

public sealed class TenantResolutionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, HttpCurrentTenant tenant, IRestaurantRepository restaurants, IOptions<AppOptions> options)
    {
        if (context.Request.Path == "/health") { await next(context); return; }
        var host = context.Request.Host.Host;
        var root = options.Value.RootDomain;
        if (host.Equals("www." + root, StringComparison.OrdinalIgnoreCase)) { await next(context); return; }
        if (host.Equals("admin." + root, StringComparison.OrdinalIgnoreCase)) { tenant.IsAdminHost = true; }
        else if (host.EndsWith("." + root, StringComparison.OrdinalIgnoreCase))
        {
            var slug = host[..^(root.Length + 1)].ToLowerInvariant();
            if (SlugRules.IsValid(slug) && !ReservedSubdomains.IsReserved(slug) && await restaurants.ResolveAsync(slug, context.RequestAborted) is { } restaurant) { tenant.RestaurantId = restaurant.Id; }
            else { await NotFoundAsync(context); return; }
        }
        else if (!host.Equals(root, StringComparison.OrdinalIgnoreCase)) { await NotFoundAsync(context); return; }
        await next(context);
    }
    private static Task NotFoundAsync(HttpContext context)
    {
        context.Response.StatusCode = 404;
        return context.Response.WriteAsJsonAsync(new ResponseModel<object>(false, null, new("tenant.not_found", "Not found."), context.TraceIdentifier), context.RequestAborted);
    }
}
