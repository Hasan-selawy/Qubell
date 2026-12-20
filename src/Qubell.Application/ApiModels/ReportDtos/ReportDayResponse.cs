namespace Qubell.Application.ApiModels.ReportDtos;

public sealed record ReportDayResponse(DateOnly Date, long Created, long Collected, long Cancelled);
