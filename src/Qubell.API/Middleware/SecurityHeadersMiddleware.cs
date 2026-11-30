using Microsoft.AspNetCore.Antiforgery;
namespace Qubell.API.Middleware;

public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IAntiforgery antiforgery)
    {
        context.Response.Headers.XContentTypeOptions = "nosniff";
        context.Response.Headers.ContentSecurityPolicy = "default-src 'self'; frame-ancestors 'none'";
        context.Response.Headers["Referrer-Policy"] = "no-referrer";
        context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        context.Response.Headers.CacheControl = "no-store";
        // Browser GETs arrive over HTTPS (directly or via forwarded proto). Internal HTTP calls
        // from the Next.js server, such as public branding, cannot store a Secure antiforgery cookie.
        if (HttpMethods.IsGet(context.Request.Method) && context.Request.Path.StartsWithSegments("/api") && context.Request.IsHttps)
        {
            var tokens = antiforgery.GetAndStoreTokens(context);
            context.Response.Headers["X-XSRF-TOKEN"] = tokens.RequestToken;
            context.Response.Cookies.Append("XSRF-TOKEN", tokens.RequestToken!, new CookieOptions { Secure = true, HttpOnly = false, SameSite = SameSiteMode.Strict, Path = "/" });
        }
        await next(context);
    }
}
