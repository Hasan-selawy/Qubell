namespace Qubell.Infrastructure.Models;

public sealed class Branch : EntityBase
{
    public Guid RestaurantId { get; set; }

    public string Name { get; set; } = "";

    public string? ReviewUrl { get; set; }
    public string? SocialUrl { get; set; }

    public DateTimeOffset? ArchivedAt { get; set; }
}
