namespace Qubell.Infrastructure.Models;

/// <summary>Per-branch numbering state. Creating an order or resetting numbering locks this row.</summary>
public sealed class BranchCounter
{
    public Guid BranchId { get; set; }

    public long Run { get; set; } = 1;

    public int LastNumber { get; set; }

    public long QueueRevision { get; set; }
}
