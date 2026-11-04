using Microsoft.EntityFrameworkCore;
using Qubell.Infrastructure.Context;
using Qubell.Infrastructure.Repositories.Abstractions;
namespace Qubell.Infrastructure.Repositories;

public sealed class ReportRepository(QubellDbContext db) : IReportRepository
{
    public Task<List<ReportAggregateRow>> AggregateAsync(Guid restaurantId, Guid? branchId, DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct) => db.Database.SqlQuery<ReportAggregateRow>($"""
        SELECT b.id AS "branch_id", b.name AS "branch_name", count(o.id) AS "created",
               count(o.id) FILTER (WHERE o.status='COLLECTED') AS "collected",
               count(o.id) FILTER (WHERE o.status='CANCELLED') AS "cancelled",
               count(o.id) FILTER (WHERE o.status IN ('PREPARING','READY')) AS "active",
               percentile_cont(0.5) WITHIN GROUP (ORDER BY extract(epoch FROM (o.ready_at-o.created_at))::double precision)
                   FILTER (WHERE o.ready_at >= {fromUtc} AND o.ready_at < {toUtc}) AS "prepare_median_seconds",
               avg(extract(epoch FROM (o.ready_at-o.created_at))::double precision)
                   FILTER (WHERE o.ready_at >= {fromUtc} AND o.ready_at < {toUtc}) AS "prepare_average_seconds",
               percentile_cont(0.5) WITHIN GROUP (ORDER BY extract(epoch FROM (o.collected_at-o.ready_at))::double precision)
                   FILTER (WHERE o.collected_at >= {fromUtc} AND o.collected_at < {toUtc}) AS "pickup_median_seconds",
               avg(extract(epoch FROM (o.collected_at-o.ready_at))::double precision)
                   FILTER (WHERE o.collected_at >= {fromUtc} AND o.collected_at < {toUtc}) AS "pickup_average_seconds"
        FROM branches b
        LEFT JOIN orders o ON o.branch_id=b.id AND o.restaurant_id={restaurantId} AND o.created_at>={fromUtc} AND o.created_at<{toUtc}
        WHERE b.restaurant_id={restaurantId} AND ({branchId}::uuid IS NULL OR b.id={branchId})
        GROUP BY b.id,b.name ORDER BY b.name,b.id
        """).ToListAsync(ct);
}
