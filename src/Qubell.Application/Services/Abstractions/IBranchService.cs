using Qubell.Application.ApiModels.AdminDtos;
using Qubell.Application.ApiModels.BranchDtos;
using Qubell.Shared.Common;
namespace Qubell.Application.Services.Abstractions;

public interface IBranchService
{
    Task<ServiceResult<IReadOnlyList<BranchResponse>>> ListAsync(CancellationToken ct);
    Task<ServiceResult<BranchResponse>> CreateAsync(BranchRequest request, CancellationToken ct);
    Task<ServiceResult<BranchResponse>> ArchiveAsync(Guid restaurantId, Guid id, bool archive, CancellationToken ct);
    Task<ServiceResult<bool>> ResetAsync(Guid restaurantId, Guid id, PasswordRequest request, CancellationToken ct);
    Task<ServiceResult<bool>> ResetOwnedAsync(Guid id, PasswordRequest request, CancellationToken ct);
    Task<ServiceResult<BranchResponse>> ReviewAsync(Guid id, ReviewUrlRequest request, CancellationToken ct);
}

