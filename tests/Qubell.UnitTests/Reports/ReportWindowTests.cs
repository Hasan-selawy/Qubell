using Qubell.Application.Services;
using Qubell.Shared.Utilities;
using Shouldly;
using Xunit;
namespace Qubell.UnitTests.Reports;

public sealed class ReportWindowTests
{
    [Theory]
    [InlineData("2026-03-08T12:00:00Z", 23)]
    [InlineData("2026-11-01T12:00:00Z", 25)]
    public void Daylight_saving_uses_calendar_days(string instant, int hours)
    {
        var now = DateTimeOffset.Parse(instant, System.Globalization.CultureInfo.InvariantCulture); var window = ReportPeriodWindow.Create("Today", "America/New_York", now);
        (window.ToUtc - window.FromUtc).TotalHours.ShouldBe(hours);
    }
    [Fact]
    public void Amman_period_starts_at_local_midnight()
    {
        var now = new DateTimeOffset(2026, 11, 4, 22, 0, 0, TimeSpan.Zero); var window = ReportPeriodWindow.Create("Last7Days", "Asia/Amman", now);
        window.FromDate.ShouldBe(new DateOnly(2026, 10, 30)); window.FromUtc.ShouldBe(new DateTimeOffset(2026, 10, 29, 21, 0, 0, TimeSpan.Zero)); window.ToDate.ShouldBe(new DateOnly(2026, 11, 5));
    }
    [Fact]
    public void Previous_window_uses_same_local_day_count_across_dst()
    {
        var day = new DateOnly(2026, 3, 9);
        var current = ReportPeriodWindow.Create("Custom", "America/New_York", default, day, day);
        var previous = current.Previous("America/New_York");
        previous.FromDate.ShouldBe(day.AddDays(-1));
        previous.ToDate.ShouldBe(previous.FromDate);
        previous.ToUtc.ShouldBe(current.FromUtc);
        (previous.ToUtc - previous.FromUtc).TotalHours.ShouldBe(23);
    }
    [Theory]
    [InlineData("=1+1")]
    [InlineData("  @SUM(1)")]
    [InlineData("-1+2")]
    [InlineData("+cmd")]
    [InlineData("\tcmd")]
    public void Csv_formula_injection_guard(string cell) => CsvWriter.Cell(cell).ShouldStartWith("\"'");
}
