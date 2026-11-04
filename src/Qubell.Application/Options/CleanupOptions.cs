namespace Qubell.Application.Options;

public sealed class CleanupOptions
{
    public TimeSpan PushDeliveryRetention { get; set; } = TimeSpan.FromDays(7);

    public TimeSpan ProcessedOutboxRetention { get; set; } = TimeSpan.FromDays(7);

    public TimeSpan ThrottleRetention { get; set; } = TimeSpan.FromDays(1);
}
