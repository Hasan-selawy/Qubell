using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qubell.API.Filters;
using Qubell.Application.ApiModels.ReportDtos;
using Qubell.Application.Services.Abstractions;
using Qubell.Shared.Common;
namespace Qubell.API.Controllers.V1.Owner;

[Authorize(Policy = "Owner"), TenantHostOnly]
[Route("api/v{version:apiVersion}/owner")]
public sealed class ReportsController(IReportService service) : BaseApiController
{
    [ProducesResponseType<ResponseModel<ReportResponse>>(StatusCodes.Status200OK)]
    [HttpGet("reports")] public async Task<IActionResult> Get([FromQuery] ReportRequest request, CancellationToken ct) => ApiResponse(await service.GetAsync(request, ct));
    [HttpGet("reports.csv")] public async Task<IActionResult> Csv([FromQuery] ReportRequest request, CancellationToken ct) => CsvResponse(await service.CsvAsync(request, ct));
}
