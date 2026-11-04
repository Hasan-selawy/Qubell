namespace Qubell.Application.Services;

public sealed record ReportPeriodWindow(DateOnly FromDate, DateOnly ToDate, DateTimeOffset FromUtc, DateTimeOffset ToUtc)
{
    public static ReportPeriodWindow Create(string period, string timeZone, DateTimeOffset now)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(timeZone);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        var days = period switch { "Today" => 1, "Last7Days" => 7, "Last30Days" => 30, _ => throw new ArgumentOutOfRangeException(nameof(period)) };
        var start = today.AddDays(1 - days); var end = today.AddDays(1);
        return new(start, end.AddDays(-1), Boundary(start, zone), Boundary(end, zone));
    }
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
