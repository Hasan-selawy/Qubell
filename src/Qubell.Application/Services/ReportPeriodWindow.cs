namespace Qubell.Application.Services;

public sealed record ReportPeriodWindow(DateOnly FromDate, DateOnly ToDate, DateTimeOffset FromUtc, DateTimeOffset ToUtc)
{
    public static ReportPeriodWindow Create(string period, string timeZone, DateTimeOffset now,
        DateOnly? from = null, DateOnly? to = null)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(timeZone);
        if (period == "Custom" && from is { } startDate && to is { } endDate)
        {
            return Between(startDate, endDate, zone);
        }
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        var days = period switch { "Today" => 1, "Last7Days" => 7, "Last30Days" => 30, _ => throw new ArgumentOutOfRangeException(nameof(period)) };
        return Between(today.AddDays(1 - days), today, zone);
    }

    public ReportPeriodWindow Previous(string timeZone) => Between(
        FromDate.AddDays(FromDate.DayNumber - ToDate.DayNumber - 1), FromDate.AddDays(-1),
        TimeZoneInfo.FindSystemTimeZoneById(timeZone));

    private static ReportPeriodWindow Between(DateOnly start, DateOnly end, TimeZoneInfo zone) =>
        new(start, end, Boundary(start, zone), Boundary(end.AddDays(1), zone));

    private static DateTimeOffset Boundary(DateOnly date, TimeZoneInfo zone)
    {
        var local = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        if (zone.IsInvalidTime(local))
        {
            var invalid = local; var valid = local;
            do { valid = valid.AddMinutes(1); } while (zone.IsInvalidTime(valid));
            while (valid.Ticks - invalid.Ticks > 1) { var midpoint = new DateTime(invalid.Ticks + (valid.Ticks - invalid.Ticks) / 2, DateTimeKind.Unspecified); if (zone.IsInvalidTime(midpoint)) { invalid = midpoint; } else { valid = midpoint; } }
            local = valid;
        }
        return zone.IsAmbiguousTime(local) ? new DateTimeOffset(local, zone.GetAmbiguousTimeOffsets(local).Max()).ToUniversalTime() : TimeZoneInfo.ConvertTimeToUtc(local, zone);
    }
}
