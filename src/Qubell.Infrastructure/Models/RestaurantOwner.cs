namespace Qubell.Infrastructure.Models;

public sealed class RestaurantOwner
{
    public Guid RestaurantId { get; set; }

    public Guid UserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
