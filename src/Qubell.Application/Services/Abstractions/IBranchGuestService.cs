using Qubell.Application.ApiModels.GuestDtos;
using Qubell.Application.ApiModels.OrderDtos;
using Qubell.Shared.Common;
namespace Qubell.Application.Services.Abstractions;

public interface IBranchGuestService
{
    Task<ServiceResult<IReadOnlyList<Qubell.Application.ApiModels.BranchDtos.BranchResponse>>> ListAsync(Guid restaurantId, CancellationToken ct);
    Task<ServiceResult<BranchGuestResponse>> GetAsync(Guid id, CancellationToken ct);
    Task<ServiceResult<BranchLookupResponse>> LookupAsync(BranchLookupRequest request, CancellationToken ct);
    Task<ServiceResult<BranchLookupResponse>> LatestAsync(Guid branchId, CancellationToken ct);
    Task<ServiceResult<QrResponse>> QrAsync(BranchAccessRequest request, CancellationToken ct);
}
