using Microsoft.EntityFrameworkCore;
using Qubell.Infrastructure.Context;
using Qubell.Infrastructure.Repositories.Abstractions;

namespace Qubell.Infrastructure.Repositories;

public sealed class ReportRepository(QubellDbContext db) : IReportRepository
{
    public Task<List<ReportAggregateRow>> AggregateAsync(Guid restaurantId, Guid? branchId, string timeZone,
        DateTimeOffset previousFromUtc, DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct) =>
        db.Database.SqlQuery<ReportAggregateRow>($"""
            WITH periods(previous, start_at, end_at) AS (
                VALUES (true, {previousFromUtc}::timestamptz, {fromUtc}::timestamptz),
                       (false, {fromUtc}::timestamptz, {toUtc}::timestamptz)
            ), scoped AS (
                SELECT p.previous, b.id AS branch_id, b.name AS branch_name, o.id, o.status,
                       CASE WHEN NOT p.previous THEN (o.created_at AT TIME ZONE {timeZone})::date END AS day,
                       CASE WHEN NOT p.previous THEN extract(hour FROM o.created_at AT TIME ZONE {timeZone})::integer END AS hour,
                       CASE WHEN o.ready_at >= p.start_at AND o.ready_at < p.end_at
                            THEN extract(epoch FROM (o.ready_at-o.created_at))::double precision END AS preparation,
                       CASE WHEN o.collected_at >= p.start_at AND o.collected_at < p.end_at
                            THEN extract(epoch FROM (o.collected_at-o.ready_at))::double precision END AS pickup
                FROM periods p CROSS JOIN branches b
                LEFT JOIN orders o ON o.branch_id=b.id AND o.restaurant_id={restaurantId}
                    AND o.created_at >= p.start_at AND o.created_at < p.end_at
                WHERE b.restaurant_id={restaurantId} AND ({branchId}::uuid IS NULL OR b.id={branchId})
            )
            SELECT previous, branch_id, branch_name, day, hour, count(id) AS created,
                   count(id) FILTER (WHERE status='COLLECTED') AS collected,
                   count(id) FILTER (WHERE status='CANCELLED') AS cancelled,
                   count(id) FILTER (WHERE status IN ('PREPARING','READY')) AS active,
                   percentile_cont(0.5) WITHIN GROUP (ORDER BY preparation) AS prepare_median_seconds,
                   avg(preparation) AS prepare_average_seconds,
                   percentile_cont(0.5) WITHIN GROUP (ORDER BY pickup) AS pickup_median_seconds,
                   avg(pickup) AS pickup_average_seconds
            FROM scoped
            GROUP BY previous, GROUPING SETS ((branch_id, branch_name), (), (day), (hour))
            HAVING (grouping(day, hour) = 3 OR day IS NOT NULL OR hour IS NOT NULL)
            ORDER BY branch_name, branch_id
            """).ToListAsync(ct);
}
