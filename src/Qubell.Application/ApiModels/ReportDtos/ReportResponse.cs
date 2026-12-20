namespace Qubell.Application.ApiModels.ReportDtos;

public sealed record ReportResponse(Guid RestaurantId, string TimeZone, string Period, DateOnly FromDate, DateOnly ToDate,
    DateTimeOffset FromUtc, DateTimeOffset ToUtc, IReadOnlyList<BranchReportResponse> Branches, ReportMetrics Summary,
    ReportMetrics Previous, DateOnly PreviousFromDate, DateOnly PreviousToDate, IReadOnlyList<ReportDayResponse> Daily,
    IReadOnlyList<ReportHourResponse> Hourly);
