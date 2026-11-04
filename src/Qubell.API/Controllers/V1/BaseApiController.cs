using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Qubell.Shared.Common;
namespace Qubell.API.Controllers.V1;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/[controller]")]
public abstract class BaseApiController : ControllerBase
{
    protected IActionResult FileResponse(Qubell.Shared.Common.ServiceResult<Qubell.Application.ApiModels.RestaurantDtos.LogoResponse> result) => result is { IsSuccess: true, Data: { } logo } ? File(logo.Content, logo.ContentType) : ApiResponse(result);
    protected IActionResult CsvResponse(ServiceResult<string> result) => result.IsSuccess ? File(System.Text.Encoding.UTF8.GetBytes(result.Data!), "text/csv; charset=utf-8", "reports.csv") : ApiResponse(result);
    protected ObjectResult ApiResponse<T>(ServiceResult<T> result) => StatusCode(result.ErrorType switch
    {
        ErrorType.Validation => 400,
        ErrorType.Unauthenticated => 401,
        ErrorType.Forbidden => 403,
        ErrorType.NotFound => 404,
        ErrorType.Conflict => 409,
        ErrorType.Throttled => 429,
        ErrorType.Unexpected => 500,
        _ => 200,
    }, new ResponseModel<T>(result.IsSuccess, result.Data, result.Error, HttpContext.TraceIdentifier));
}
