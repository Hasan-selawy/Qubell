namespace Qubell.Infrastructure.Models;

public sealed class AdminAuditLog
{
    public long Id { get; set; }

    public Guid ActorUserId { get; set; }

    public string Action { get; set; } = "";

    public string EntityType { get; set; } = "";

    public Guid? EntityId { get; set; }

    /// <summary>JSON text stored as jsonb.</summary>
    public string Data { get; set; } = "{}";

    public DateTimeOffset CreatedAt { get; set; }
}
