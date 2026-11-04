namespace Qubell.Infrastructure.Repositories;

public sealed class ReportAggregateRow
{
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = "";
    public long Created { get; set; }
    public long Collected { get; set; }
    public long Cancelled { get; set; }
    public long Active { get; set; }
    public double? PrepareMedianSeconds { get; set; }
    public double? PrepareAverageSeconds { get; set; }
    public double? PickupMedianSeconds { get; set; }
    public double? PickupAverageSeconds { get; set; }
}
