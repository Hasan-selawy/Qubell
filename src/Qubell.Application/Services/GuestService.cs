using Qubell.Application.ApiModels.GuestDtos;
using Qubell.Application.Services.Abstractions;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;
using Qubell.Infrastructure.Repositories.Abstractions;
using Qubell.Shared.Common;
using Qubell.Shared.Utilities;
namespace Qubell.Application.Services;

public sealed class GuestService(IGuestLinkRepository links, IRestaurantRepository restaurants, IBranchRepository branches, ICurrentTenant tenant, TimeProvider clock, IOrderRepository orders, Microsoft.Extensions.Options.IOptions<Qubell.Application.Options.PushOptions>? push = null) : IGuestService
{
    public async Task<GuestLink?> ResolveAsync(string token, CancellationToken ct)
    {
        if (tenant.RestaurantId is not { } rid || token.Length != 64 || token.Any(c => !char.IsAsciiHexDigit(c))) { return null; }
        var link = await links.ResolveAsync(rid, Sha256.Hash(token), clock.GetUtcNow(), ct);
        if (link is null || link.Order.Status == OrderStatus.Cancelled || await branches.FindAsync(rid, link.Order.BranchId, false, ct) is not { ArchivedAt: null }) { return null; }
        return link;
    }
    public async Task<ServiceResult<GuestResponse>> GetAsync(string token, CancellationToken ct)
    {
        var link = await ResolveAsync(token, ct);
        if (link is null || await restaurants.FindAsync(link.Order.RestaurantId, false, ct) is not { ArchivedAt: null } r) { return ServiceResult<GuestResponse>.Fail(ErrorType.NotFound, "guest.not_found", "Not found."); }
        var branch = await branches.FindAsync(r.Id, link.Order.BranchId, false, ct);
        var o = link.Order;
        int? ahead = o.Status == OrderStatus.Preparing ? await orders.CountPreparingBeforeAsync(r.Id, o.BranchId, o.QueueSequence, ct) : null;
        return ServiceResult<GuestResponse>.Success(new(o.Id, o.Number, o.Status.ToString().ToUpperInvariant(), o.Revision, r.Name, o.Status == OrderStatus.Collected ? branch?.ReviewUrl : null, push?.Value.IsConfigured == true ? push.Value.PublicKey : null, ahead, o.BranchId, o.Status == OrderStatus.Collected ? branch?.SocialUrl : null));
    }
}
