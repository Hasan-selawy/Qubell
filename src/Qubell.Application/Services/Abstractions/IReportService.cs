using Qubell.Application.ApiModels.ReportDtos;
using Qubell.Shared.Common;
namespace Qubell.Application.Services.Abstractions;

public interface IReportService
{
    Task<ServiceResult<ReportResponse>> GetAsync(ReportRequest request, CancellationToken ct);
    Task<ServiceResult<string>> CsvAsync(ReportRequest request, CancellationToken ct);
}
