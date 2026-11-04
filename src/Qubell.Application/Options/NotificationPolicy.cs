namespace Qubell.Application.Options;

public static class NotificationPolicy
{
    public const int Batch = 20;

    public const int MaxAttempts = 5;

    public const int PushTtlSeconds = 900;

    public static readonly TimeSpan Lease = TimeSpan.FromSeconds(60);

    public static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(10);

    public static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(15);

    public static TimeSpan RetryDelay(int attempt) => attempt switch
    {
        <= 1 => TimeSpan.FromSeconds(5),
        2 => TimeSpan.FromSeconds(15),
        _ => TimeSpan.FromSeconds(45),
    };
}
