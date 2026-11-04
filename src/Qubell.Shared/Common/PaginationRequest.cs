namespace Qubell.Shared.Common;

public sealed record PaginationRequest(int Page = 1, int PageSize = 50);
