using Qubell.Infrastructure.Models.Enums;

namespace Qubell.Infrastructure.Models;

public sealed class PushSubscription : EntityBase
{
    public Guid OrderId { get; set; }

    public Guid GuestLinkId { get; set; }

    public Guid RestaurantId { get; set; }

    public Guid BranchId { get; set; }

    public string Endpoint { get; set; } = "";

    public string P256dh { get; set; } = "";

    public string Auth { get; set; } = "";

    public Language Language { get; set; } = Language.Ar;

    public DateTimeOffset ExpiresAt { get; set; }
}
