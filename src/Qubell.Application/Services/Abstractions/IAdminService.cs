using Qubell.Application.ApiModels.AdminDtos;
using Qubell.Shared.Common;
namespace Qubell.Application.Services.Abstractions;

public interface IAdminService
{
    Task<ServiceResult<IReadOnlyList<OwnerResponse>>> ListOwnersAsync(CancellationToken ct);
    Task<ServiceResult<OwnerResponse>> CreateOwnerAsync(CreateOwnerRequest request, CancellationToken ct);
    Task<ServiceResult<bool>> ResetOwnerAsync(Guid id, PasswordRequest request, CancellationToken ct);
    Task<ServiceResult<bool>> DisableOwnerAsync(Guid id, CancellationToken ct);
}
