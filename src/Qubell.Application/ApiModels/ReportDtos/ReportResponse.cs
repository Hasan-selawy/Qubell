namespace Qubell.Application.ApiModels.ReportDtos;

public sealed record ReportResponse(Guid RestaurantId, string TimeZone, string Period, DateOnly FromDate, DateOnly ToDate, DateTimeOffset FromUtc, DateTimeOffset ToUtc, IReadOnlyList<BranchReportResponse> Branches);
