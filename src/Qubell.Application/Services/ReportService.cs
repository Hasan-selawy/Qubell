using System.Globalization;
using System.Text;
using FluentValidation;
using Qubell.Application.ApiModels.ReportDtos;
using Qubell.Application.Services.Abstractions;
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
        var window = ReportPeriodWindow.Create(request.Period, restaurant.TimeZone, clock.GetUtcNow());
        var rows = await reports.AggregateAsync(rid, request.BranchId, window.FromUtc, window.ToUtc, ct);
        return ServiceResult<ReportResponse>.Success(new(rid, restaurant.TimeZone, request.Period, window.FromDate, window.ToDate, window.FromUtc, window.ToUtc, rows.Select(r => new BranchReportResponse(r.BranchId, r.BranchName, r.Created, r.Collected, r.Cancelled, r.Active, r.PrepareMedianSeconds, r.PrepareAverageSeconds, r.PickupMedianSeconds, r.PickupAverageSeconds)).ToArray()));
    }
    public async Task<ServiceResult<string>> CsvAsync(ReportRequest request, CancellationToken ct)
    {
        var result = await GetAsync(request, ct);
        if (!result.IsSuccess) { return new(null, result.Error, result.ErrorType); }
        var csv = new StringBuilder(CsvWriter.Row(["Branch", "Created", "Collected", "Cancelled", "Active", "Preparation median seconds", "Preparation average seconds", "Pickup median seconds", "Pickup average seconds"]));
        foreach (var b in result.Data!.Branches)
        {
            csv.Append(CsvWriter.Row([b.BranchName, b.Created.ToString(CultureInfo.InvariantCulture), b.Collected.ToString(CultureInfo.InvariantCulture), b.Cancelled.ToString(CultureInfo.InvariantCulture), b.Active.ToString(CultureInfo.InvariantCulture), b.PrepareMedianSeconds?.ToString(CultureInfo.InvariantCulture), b.PrepareAverageSeconds?.ToString(CultureInfo.InvariantCulture), b.PickupMedianSeconds?.ToString(CultureInfo.InvariantCulture), b.PickupAverageSeconds?.ToString(CultureInfo.InvariantCulture)]));
        }
        return ServiceResult<string>.Success(csv.ToString());
    }
}
