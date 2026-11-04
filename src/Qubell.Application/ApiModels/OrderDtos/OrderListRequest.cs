namespace Qubell.Application.ApiModels.OrderDtos;

public sealed record OrderListRequest(int Page = 1, int PageSize = 50, Guid? BranchId = null, string? Status = null);
