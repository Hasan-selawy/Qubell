using Qubell.Application.ApiModels.AuthDtos;
using Qubell.Shared.Common;
namespace Qubell.Application.Services.Abstractions;

public interface IAuthService
{
    Task<ServiceResult<LoginResponse>> LoginAsync(LoginRequest request, CancellationToken ct);
    Task<ServiceResult<LoginResponse>> VerifyAsync(TwoFactorRequest request, CancellationToken ct);
    Task<ServiceResult<bool>> LogoutAsync(CancellationToken ct);
    Task<ServiceResult<AccountResponse>> MeAsync(CancellationToken ct);
    Task<SessionResponse?> ValidateSessionAsync(Guid sessionId, CancellationToken ct);
}
