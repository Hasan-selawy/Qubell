using Qubell.Infrastructure.Models;
namespace Qubell.Infrastructure.Repositories.Abstractions;

public interface IRestaurantRepository : IRepository<Restaurant>
{
    Task<List<Restaurant>> ListAdminAsync(CancellationToken ct);
    void AddOwner(RestaurantOwner owner);
    Task<bool> SlugTakenAsync(string slug, CancellationToken ct);
    Task<RestaurantLogo?> LogoAsync(Guid restaurantId, bool admin, CancellationToken ct);
    Task<byte[]?> LogoHashAsync(Guid restaurantId, bool admin, CancellationToken ct);
    void AddLogo(RestaurantLogo logo);
    Task<Restaurant?> FindAsync(Guid id, bool admin, CancellationToken ct);
    Task<Restaurant?> ResolveAsync(string slug, CancellationToken ct);
}
