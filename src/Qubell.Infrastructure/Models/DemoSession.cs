namespace Qubell.Infrastructure.Models;

public sealed class DemoSession
{
    public Guid Id { get; set; }
    public string CounterHash { get; set; } = "";
    public DateTimeOffset ExpiresAt { get; set; }
}
