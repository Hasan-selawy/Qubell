namespace Qubell.API.Hubs;

public interface IOrdersHubClient
{
    Task Changed(Guid orderId, long revision);

    Task QueueChanged();
}
