namespace Qubell.Infrastructure.Models;

public sealed class DemoBudget
{
    public string Key { get; set; } = "";
    public DateTimeOffset Window { get; set; }
    public int Used { get; set; }
}
