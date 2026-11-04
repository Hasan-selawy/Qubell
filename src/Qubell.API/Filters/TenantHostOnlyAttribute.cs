using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Qubell.Application.Services.Abstractions;
using Qubell.Shared.Common;
namespace Qubell.API.Filters;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class TenantHostOnlyAttribute : Attribute, IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var tenant = context.HttpContext.RequestServices.GetRequiredService<ICurrentTenant>();
        if (tenant.RestaurantId is null) { context.Result = new NotFoundObjectResult(new ResponseModel<object>(false, null, new("tenant.not_found", "Not found."), context.HttpContext.TraceIdentifier)); }
    }
}
