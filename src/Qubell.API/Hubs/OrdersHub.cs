using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Qubell.Application.Services.Abstractions;

namespace Qubell.API.Hubs;

public sealed class OrdersHub(IGuestService guests) : Hub<IOrdersHubClient>
{
    private const string FollowedKey = "OrdersHub_Followed";
    private const string BranchKey = "OrdersHub_Branch";
    private const string RestaurantKey = "OrdersHub_Restaurant";

    [AllowAnonymous]
    public async Task<bool> FollowOrder(string? token)
    {
        if (Context.Items.ContainsKey(FollowedKey))
        {
            Context.Abort();
            return false;
        }

        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        var result = await guests.GetAsync(token, Context.ConnectionAborted);
        if (!result.IsSuccess || result.Data is null)
        {
            return false;
        }

        Context.Items[FollowedKey] = result.Data.OrderId;
        await Groups.AddToGroupAsync(Context.ConnectionId, HubGroups.Order(result.Data.OrderId), Context.ConnectionAborted);
        if (result.Data.BranchId is { } branchId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, HubGroups.BranchQueue(branchId), Context.ConnectionAborted);
        }
        return true;
    }

    [Authorize(Roles = "Branch")]
    public async Task<bool> JoinBranch()
    {
        if (Context.Items.ContainsKey(BranchKey))
        {
            Context.Abort();
            return false;
        }

        if (!Guid.TryParse(Context.User?.FindFirstValue("branch_id"), out var branchId))
        {
            return false;
        }

        Context.Items[BranchKey] = branchId;
        await Groups.AddToGroupAsync(Context.ConnectionId, HubGroups.Branch(branchId), Context.ConnectionAborted);
        return true;
    }

    [Authorize(Roles = "Owner")]
    public async Task<bool> JoinRestaurant()
    {
        if (Context.Items.ContainsKey(RestaurantKey))
        {
            Context.Abort();
            return false;
        }

        if (!Guid.TryParse(Context.User?.FindFirstValue("restaurant_id"), out var restaurantId))
        {
            return false;
        }

        Context.Items[RestaurantKey] = restaurantId;
        await Groups.AddToGroupAsync(Context.ConnectionId, HubGroups.Restaurant(restaurantId), Context.ConnectionAborted);
        return true;
    }
}
