namespace Qubell.Infrastructure.Repositories.Abstractions;

public interface IReportRepository
{
    Task<List<ReportAggregateRow>> AggregateAsync(Guid restaurantId, Guid? branchId, string timeZone,
        DateTimeOffset previousFromUtc, DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct);
}
