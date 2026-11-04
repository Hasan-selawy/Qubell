namespace Qubell.Infrastructure.Repositories.Abstractions;

public interface IReportRepository
{
    Task<List<ReportAggregateRow>> AggregateAsync(Guid restaurantId, Guid? branchId, DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct);
}
