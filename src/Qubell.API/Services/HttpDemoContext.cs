using Microsoft.Extensions.Options;
using Qubell.Application.Options;
using Qubell.Application.Services.Abstractions;
namespace Qubell.API.Services;

public sealed class HttpDemoContext(IHttpContextAccessor accessor, IHostEnvironment environment, IOptions<AppOptions> options) : IDemoContext
{
    private HttpContext Http => accessor.HttpContext!;
    private string Name => environment.IsDevelopment() ? "qubell-demo" : "__Host-qubell-demo";
    public string? Token => Http.Request.Cookies[Name];
    public string Address => Http.Connection.RemoteIpAddress?.ToString() ?? "shared";
    public bool IsPublicHost => !Http.Request.PathBase.HasValue && Http.Request.Host.Host.Equals(options.Value.RootDomain, StringComparison.OrdinalIgnoreCase);
    private CookieOptions Cookie => new() { HttpOnly = true, Secure = !environment.IsDevelopment() || Http.Request.IsHttps, SameSite = SameSiteMode.Strict, Path = "/" };
    public void IssueCookie(string token, DateTimeOffset expires) { var cookie = Cookie; cookie.Expires = expires; Http.Response.Cookies.Append(Name, token, cookie); }
    public void Clear() => Http.Response.Cookies.Delete(Name, Cookie);
}
