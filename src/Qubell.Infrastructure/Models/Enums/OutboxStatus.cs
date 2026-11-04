namespace Qubell.Infrastructure.Models.Enums;

public enum OutboxStatus
{
    Pending,
    Processing,
    Sent,
    Failed,
    Expired,
}
