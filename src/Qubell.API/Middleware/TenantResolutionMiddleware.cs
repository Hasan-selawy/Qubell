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
        if (options.Value.SingleHost)
        {
            if (!host.Equals(root, StringComparison.OrdinalIgnoreCase) ||
                !await ResolvePathAsync(context, tenant, restaurants))
            {
                await NotFoundAsync(context);
                return;
            }
            await next(context);
            return;
        }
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
    private static async Task<bool> ResolvePathAsync(HttpContext context, HttpCurrentTenant tenant, IRestaurantRepository restaurants)
    {
        var request = context.Request;
        if (request.Path.StartsWithSegments("/admin", out var adminPath))
        {
            if (!adminPath.StartsWithSegments("/api")) { return false; }
            tenant.IsAdminHost = true;
            request.PathBase = request.PathBase.Add("/admin");
            request.Path = adminPath;
        }
        else if (request.Path.StartsWithSegments("/r"))
        {
            var parts = request.Path.Value!.Split('/', 4);
            if (parts.Length != 4) { return false; }
            var slug = parts[2];
            var scopedPath = new PathString("/" + parts[3]);
            if ((!scopedPath.StartsWithSegments("/api") && !scopedPath.StartsWithSegments("/hubs")) ||
                !SlugRules.IsValid(slug) || ReservedSubdomains.IsReserved(slug) ||
                await restaurants.ResolveAsync(slug, context.RequestAborted) is not { } restaurant)
            {
                return false;
            }
            tenant.RestaurantId = restaurant.Id;
            request.PathBase = request.PathBase.Add($"/r/{slug}");
            request.Path = scopedPath;
        }
        return true;
    }
    private static Task NotFoundAsync(HttpContext context)
    {
        context.Response.StatusCode = 404;
        return context.Response.WriteAsJsonAsync(new ResponseModel<object>(false, null, new("tenant.not_found", "Not found."), context.TraceIdentifier), context.RequestAborted);
    }
}
