namespace Qubell.API.Hubs;

public static class HubGroups
{
    public static string Branch(Guid branchId) => $"branch:{branchId}";

    public static string BranchQueue(Guid branchId) => $"branch-queue:{branchId}";

    public static string Restaurant(Guid restaurantId) => $"restaurant:{restaurantId}";

    public static string Order(Guid orderId) => $"order:{orderId}";
}
