namespace Qubell.Application.ApiModels.ReportDtos;

public sealed record BranchReportResponse(Guid BranchId, string BranchName, long Created, long Collected, long Cancelled,
    long Active, double? PrepareMedianSeconds, double? PrepareAverageSeconds, double? PickupMedianSeconds,
    double? PickupAverageSeconds, ReportMetrics Previous)
    : ReportMetrics(Created, Collected, Cancelled, Active, PrepareMedianSeconds, PrepareAverageSeconds, PickupMedianSeconds, PickupAverageSeconds);
