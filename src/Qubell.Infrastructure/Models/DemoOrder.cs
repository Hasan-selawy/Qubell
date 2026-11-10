namespace Qubell.Infrastructure.Models;

public sealed class DemoOrder
{
    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public string GuestHash { get; set; } = "";
    public int Number { get; set; }
    public string Status { get; set; } = "PREPARING";
    public long Revision { get; set; } = 1;
    public long Sequence { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ReadyAt { get; set; }
    public DateTimeOffset? CollectedAt { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
}
