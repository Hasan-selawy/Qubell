namespace Qubell.Infrastructure.Models;

public sealed class UserSession : EntityBase
{
    public Guid UserId { get; set; }

    public DateTimeOffset LastSeenAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }
}
