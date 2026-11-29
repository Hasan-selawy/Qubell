using Qubell.Infrastructure.Models.Enums;

namespace Qubell.Infrastructure.Models;

public sealed class Restaurant : EntityBase
{
    public string Name { get; set; } = "";

    public string Slug { get; set; } = "";

    public string? PrimaryColor { get; set; }

    public string? SecondaryColor { get; set; }

    public string TimeZone { get; set; } = "UTC";

    public Language DefaultLanguage { get; set; } = Language.Ar;

    public OrderNumberingMode OrderNumberingMode { get; set; } = OrderNumberingMode.Auto;

    public KitchenScene KitchenScene { get; set; } = KitchenScene.Grill;

    public DateTimeOffset? ArchivedAt { get; set; }
}
