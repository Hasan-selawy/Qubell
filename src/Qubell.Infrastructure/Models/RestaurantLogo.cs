namespace Qubell.Infrastructure.Models;

public sealed class RestaurantLogo
{
    public Guid RestaurantId { get; set; }

    public byte[] Content { get; set; } = [];

    public string ContentType { get; set; } = "image/png";

    public int Width { get; set; }

    public int Height { get; set; }

    public byte[] Sha256 { get; set; } = [];

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
