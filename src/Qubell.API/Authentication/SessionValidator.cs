using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Options;
using Qubell.Application.Options;
using Qubell.Application.Services.Abstractions;
namespace Qubell.API.Authentication;

public sealed class SessionValidator(IAuthService auth, ICurrentTenant tenant, IOptions<AppOptions> options) : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        if (!Guid.TryParse(context.Principal?.FindFirstValue("session_id"), out var id) || await auth.ValidateSessionAsync(id, context.HttpContext.RequestAborted) is not { } session)
        {
            context.RejectPrincipal();
            // A session for another workspace on the same host is still valid there.
            if (!options.Value.SingleHost) { await context.HttpContext.SignOutAsync(); }
            return;
        }
        var claims = new List<Claim> { new("session_id", id.ToString()), new(ClaimTypes.NameIdentifier, session.UserId.ToString()), new(ClaimTypes.Role, session.Kind) };
        if (session.BranchId is { } branchId) { claims.Add(new("branch_id", branchId.ToString())); }
        if (tenant.RestaurantId is { } restaurantId) { claims.Add(new("restaurant_id", restaurantId.ToString())); }
        context.ReplacePrincipal(new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
    }
    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context) => WriteErrorAsync(context, 401, "auth.required");
    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context) => WriteErrorAsync(context, 403, "auth.forbidden");
    private static Task WriteErrorAsync(RedirectContext<CookieAuthenticationOptions> context, int status, string code)
    {
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(new Qubell.Shared.Common.ResponseModel<object>(false, null, new(code, "Access denied."), context.HttpContext.TraceIdentifier), context.HttpContext.RequestAborted);
    }
}
