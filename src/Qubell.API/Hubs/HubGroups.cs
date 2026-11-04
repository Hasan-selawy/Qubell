namespace Qubell.API.Hubs;

public static class HubGroups
{
    public static string Branch(Guid branchId) => $"branch:{branchId}";

    public static string Order(Guid orderId) => $"order:{orderId}";
}
