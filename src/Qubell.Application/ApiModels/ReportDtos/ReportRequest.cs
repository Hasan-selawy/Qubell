namespace Qubell.Application.ApiModels.ReportDtos;

public sealed record ReportRequest(string Period = "Today", Guid? BranchId = null, DateOnly? FromDate = null, DateOnly? ToDate = null);
