using Microsoft.EntityFrameworkCore;
using Qubell.Infrastructure.Context;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Repositories.Abstractions;
namespace Qubell.Infrastructure.Repositories;

public sealed class RestaurantRepository(QubellDbContext db) : Repository<Restaurant>(db), IRestaurantRepository
{
    public Task<List<Restaurant>> ListAdminAsync(CancellationToken ct) => Db.Restaurants.IgnoreQueryFilters().AsNoTracking().OrderBy(r => r.Name).ToListAsync(ct);
    public void AddOwner(RestaurantOwner owner) => Db.RestaurantOwners.Add(owner);
    public Task<bool> SlugTakenAsync(string slug, CancellationToken ct) => Db.Restaurants.IgnoreQueryFilters().AnyAsync(r => r.Slug == slug, ct);
    public Task<RestaurantLogo?> LogoAsync(Guid restaurantId, bool admin, CancellationToken ct) => (admin ? Db.RestaurantLogos.IgnoreQueryFilters() : Db.RestaurantLogos).SingleOrDefaultAsync(l => l.RestaurantId == restaurantId, ct);
    public Task<byte[]?> LogoHashAsync(Guid restaurantId, bool admin, CancellationToken ct) => (admin ? Db.RestaurantLogos.IgnoreQueryFilters() : Db.RestaurantLogos).AsNoTracking().Where(l => l.RestaurantId == restaurantId).Select(l => l.Sha256).SingleOrDefaultAsync(ct);
    public void AddLogo(RestaurantLogo logo) => Db.RestaurantLogos.Add(logo);
    public Task<Restaurant?> FindAsync(Guid id, bool admin, CancellationToken ct) => (admin ? Db.Restaurants.IgnoreQueryFilters() : Db.Restaurants).SingleOrDefaultAsync(r => r.Id == id, ct);
    public Task<Restaurant?> ResolveAsync(string slug, CancellationToken ct) => Db.Restaurants.IgnoreQueryFilters().AsNoTracking().SingleOrDefaultAsync(r => r.Slug == slug && r.ArchivedAt == null, ct);
}
