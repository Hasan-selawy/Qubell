using Qubell.Application.ApiModels.RestaurantDtos;
using Qubell.Shared.Common;
namespace Qubell.Application.Services.Abstractions;

public interface IRestaurantService
{
    Task<ServiceResult<IReadOnlyList<RestaurantResponse>>> ListAsync(CancellationToken ct);
    Task<ServiceResult<RestaurantResponse>> CreateAsync(RestaurantRequest request, CancellationToken ct);
    Task<ServiceResult<RestaurantResponse>> UpdateAsync(Guid id, UpdateRestaurantRequest request, CancellationToken ct);
    Task<ServiceResult<RestaurantResponse>> ArchiveAsync(Guid id, bool archive, CancellationToken ct);
    Task<ServiceResult<RestaurantResponse>> NumberingAsync(Guid id, NumberingModeRequest request, CancellationToken ct);
    Task<ServiceResult<RestaurantResponse>> GetAsync(CancellationToken ct);
    Task<ServiceResult<RestaurantResponse>> BrandingAsync(BrandingRequest request, CancellationToken ct);
    Task<ServiceResult<RestaurantResponse>> AdminBrandingAsync(Guid id, BrandingRequest request, CancellationToken ct);
    Task<ServiceResult<RestaurantResponse>> PublicAsync(string slug, CancellationToken ct);
    Task<ServiceResult<LogoResponse>> SaveLogoAsync(LogoRequest request, CancellationToken ct);
    Task<ServiceResult<LogoResponse>> AdminSaveLogoAsync(Guid id, LogoRequest request, CancellationToken ct);
    Task<ServiceResult<LogoResponse>> LogoAsync(Guid restaurantId, string hash, CancellationToken ct);
}
