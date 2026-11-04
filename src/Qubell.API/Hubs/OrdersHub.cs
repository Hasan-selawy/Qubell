using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Qubell.Application.Services.Abstractions;

namespace Qubell.API.Hubs;

public sealed class OrdersHub(IGuestService guests) : Hub<IOrdersHubClient>
{
    private const string FollowedKey = "OrdersHub_Followed";
    private const string BranchKey = "OrdersHub_Branch";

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
}
