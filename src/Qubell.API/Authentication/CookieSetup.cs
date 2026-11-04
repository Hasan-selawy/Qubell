using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Qubell.Application.Services.Abstractions;
namespace Qubell.API.Authentication;

public sealed class CookieSetup(IHttpContextAccessor accessor) : ICookieSession
{
    public Task SignInAsync(Guid sessionId, DateTimeOffset expiresAt, CancellationToken ct) => accessor.HttpContext!.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(new ClaimsIdentity([new Claim("session_id", sessionId.ToString())], CookieAuthenticationDefaults.AuthenticationScheme)), new AuthenticationProperties { ExpiresUtc = expiresAt, IsPersistent = true });
    public Task SignOutAsync(CancellationToken ct) => accessor.HttpContext!.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
}
