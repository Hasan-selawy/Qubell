using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Qubell.Shared.Common;
namespace Qubell.API.Filters;

public sealed class SameOriginFilter(IAntiforgery antiforgery) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var http = context.HttpContext;
        if (HttpMethods.IsGet(http.Request.Method) || HttpMethods.IsHead(http.Request.Method) || HttpMethods.IsOptions(http.Request.Method)) { return; }
        var origin = http.Request.Headers.Origin.ToString();
        bool sameOrigin = Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.GetLeftPart(UriPartial.Authority).Equals($"{http.Request.Scheme}://{http.Request.Host}", StringComparison.OrdinalIgnoreCase);
        if (sameOrigin && await antiforgery.IsRequestValidAsync(http)) { return; }
        context.Result = new ObjectResult(new ResponseModel<object>(false, null, new("auth.csrf", "Invalid request origin or antiforgery token."), http.TraceIdentifier)) { StatusCode = 403 };
    }
}
