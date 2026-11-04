namespace Qubell.Infrastructure.Models;

/// <summary>One QR link. Only the SHA-256 of the random token is stored.</summary>
public sealed class GuestLink : EntityBase
{
    public Guid OrderId { get; set; }

    public Order Order { get; set; } = null!;

    public byte[] TokenHash { get; set; } = [];

    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }
}
