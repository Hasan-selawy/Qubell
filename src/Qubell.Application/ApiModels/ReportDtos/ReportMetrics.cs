namespace Qubell.Application.ApiModels.ReportDtos;

public record ReportMetrics(long Created, long Collected, long Cancelled, long Active, double? PrepareMedianSeconds,
    double? PrepareAverageSeconds, double? PickupMedianSeconds, double? PickupAverageSeconds)
{
    public double? CompletionRate => Created == 0 ? null : (double)Collected / Created;
    public double? CancellationRate => Created == 0 ? null : (double)Cancelled / Created;
}
