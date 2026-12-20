namespace Qubell.Infrastructure.Repositories;

public sealed class ReportAggregateRow
{
    public bool Previous { get; set; }
    public Guid? BranchId { get; set; }
    public string? BranchName { get; set; }
    public DateOnly? Day { get; set; }
    public int? Hour { get; set; }
    public long Created { get; set; }
    public long Collected { get; set; }
    public long Cancelled { get; set; }
    public long Active { get; set; }
    public double? PrepareMedianSeconds { get; set; }
    public double? PrepareAverageSeconds { get; set; }
    public double? PickupMedianSeconds { get; set; }
    public double? PickupAverageSeconds { get; set; }
}
