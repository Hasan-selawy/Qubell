using System.Globalization;
using System.Text;
using FluentValidation;
using Qubell.Application.ApiModels.ReportDtos;
using Qubell.Application.Services.Abstractions;
using Qubell.Infrastructure.Repositories;
using Qubell.Infrastructure.Repositories.Abstractions;
using Qubell.Shared.Common;
using Qubell.Shared.Utilities;

namespace Qubell.Application.Services;

public sealed class ReportService(IReportRepository reports, IRestaurantRepository restaurants, IBranchRepository branches, IAccountRepository accounts,
    ICurrentTenant tenant, ICurrentUser current, IValidator<ReportRequest> validator, TimeProvider clock) : IReportService
{
    public async Task<ServiceResult<ReportResponse>> GetAsync(ReportRequest request, CancellationToken ct)
    {
        if (current.Kind != "Owner" || tenant.RestaurantId is not { } rid || current.UserId is not { } uid || !await accounts.BelongsAsync(uid, rid, ct)) { return ServiceResult<ReportResponse>.Fail(ErrorType.Forbidden, "auth.forbidden", "Access denied."); }
        if (await ServiceValidation.CheckAsync<ReportRequest, ReportResponse>(request, validator, ct) is { } invalid) { return invalid; }
        if (await restaurants.FindAsync(rid, false, ct) is not { } restaurant || request.BranchId is { } bid && await branches.FindAsync(rid, bid, false, ct) is null) { return ServiceResult<ReportResponse>.Fail(ErrorType.NotFound, "restaurant.not_found", "Not found."); }

        var zone = restaurant.TimeZone;
        var window = ReportPeriodWindow.Create(request.Period, zone, clock.GetUtcNow(), request.FromDate, request.ToDate);
        var previous = window.Previous(zone);
        var rows = await reports.AggregateAsync(rid, request.BranchId, zone, previous.FromUtc, window.FromUtc, window.ToUtc, ct);
        var currentRows = rows.Where(r => !r.Previous).ToArray();
        var previousBranches = rows.Where(r => r.Previous && r.BranchId.HasValue).ToDictionary(r => r.BranchId!.Value);
        var branchMetrics = currentRows.Where(r => r.BranchId.HasValue).Select(r => new BranchReportResponse(
            r.BranchId!.Value, r.BranchName!, r.Created, r.Collected, r.Cancelled, r.Active, r.PrepareMedianSeconds,
            r.PrepareAverageSeconds, r.PickupMedianSeconds, r.PickupAverageSeconds,
            Metrics(previousBranches.GetValueOrDefault(r.BranchId.Value)))).ToArray();

        var days = currentRows.Where(r => r.Day.HasValue).ToDictionary(r => r.Day!.Value);
        var daily = Enumerable.Range(0, window.ToDate.DayNumber - window.FromDate.DayNumber + 1).Select(index =>
        {
            var date = window.FromDate.AddDays(index);
            var row = days.GetValueOrDefault(date);
            return new ReportDayResponse(date, row?.Created ?? 0, row?.Collected ?? 0, row?.Cancelled ?? 0);
        }).ToArray();
        var hours = currentRows.Where(r => r.Hour.HasValue).ToDictionary(r => r.Hour!.Value, r => r.Created);
        var hourly = Enumerable.Range(0, 24).Select(hour => new ReportHourResponse(hour, hours.GetValueOrDefault(hour))).ToArray();

        var totals = rows.Where(r => r.BranchId is null && r.Day is null && r.Hour is null).ToDictionary(r => r.Previous);
        return ServiceResult<ReportResponse>.Success(new(rid, zone, request.Period, window.FromDate, window.ToDate,
            window.FromUtc, window.ToUtc, branchMetrics, Metrics(totals.GetValueOrDefault(false)),
            Metrics(totals.GetValueOrDefault(true)), previous.FromDate, previous.ToDate, daily, hourly));
    }

    public async Task<ServiceResult<string>> CsvAsync(ReportRequest request, CancellationToken ct)
    {
        var result = await GetAsync(request, ct);
        if (!result.IsSuccess) { return new(null, result.Error, result.ErrorType); }

        var report = result.Data!;
        var csv = new StringBuilder(CsvWriter.Row(["Branch", "Created", "Collected", "Cancelled", "Active",
            "Preparation median seconds", "Preparation average seconds", "Pickup median seconds", "Pickup average seconds",
            "Completion rate (%)", "Cancellation rate (%)", "Breakdown", "Period", "From date", "To date", "Time zone", "Local hour"]));

        void AppendMetrics(string? branch, ReportMetrics metrics, string kind, bool previous = false) =>
            csv.Append(CsvWriter.Row([branch, Number(metrics.Created), Number(metrics.Collected), Number(metrics.Cancelled), Number(metrics.Active),
                Number(metrics.PrepareMedianSeconds), Number(metrics.PrepareAverageSeconds), Number(metrics.PickupMedianSeconds),
                Number(metrics.PickupAverageSeconds), Number(metrics.CompletionRate * 100), Number(metrics.CancellationRate * 100), kind,
                previous ? "Previous" : "Current", Date(previous ? report.PreviousFromDate : report.FromDate),
                Date(previous ? report.PreviousToDate : report.ToDate), report.TimeZone, null]));

        foreach (var branch in report.Branches)
        {
            AppendMetrics(branch.BranchName, branch, "Branch");
        }
        AppendMetrics(null, report.Summary, "Total");
        AppendMetrics(null, report.Previous, "Total", true);
        foreach (var branch in report.Branches)
        {
            AppendMetrics(branch.BranchName, branch.Previous, "Branch", true);
        }
        foreach (var day in report.Daily)
        {
            csv.Append(CsvWriter.Row([null, Number(day.Created), Number(day.Collected), Number(day.Cancelled), null,
                null, null, null, null, null, null, "Day", "Current", Date(day.Date), Date(day.Date), report.TimeZone, null]));
        }
        foreach (var hour in report.Hourly)
        {
            csv.Append(CsvWriter.Row([null, Number(hour.Created), null, null, null, null, null, null, null, null, null,
                "Hour", "Current", Date(report.FromDate), Date(report.ToDate), report.TimeZone, Number(hour.Hour)]));
        }
        return ServiceResult<string>.Success(csv.ToString());
    }

    private static ReportMetrics Metrics(ReportAggregateRow? row) => row is null
        ? new(0, 0, 0, 0, null, null, null, null)
        : new(row.Created, row.Collected, row.Cancelled, row.Active, row.PrepareMedianSeconds, row.PrepareAverageSeconds,
            row.PickupMedianSeconds, row.PickupAverageSeconds);

    private static string? Number(IFormattable? value) => value?.ToString(null, CultureInfo.InvariantCulture);
    private static string Date(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
