using Qubell.Application.ApiModels.RestaurantDtos;
using Qubell.Application.ApiModels.BranchDtos;
using Qubell.Infrastructure.Models;
using Riok.Mapperly.Abstractions;
namespace Qubell.Application.Mappers;
[Mapper]
public static partial class RestaurantMapper
{
    public static RestaurantResponse Map(Restaurant r) => new(r.Id, r.Name, r.Slug, r.TimeZone, r.PrimaryColor, r.SecondaryColor, r.DefaultLanguage.ToString(), r.OrderNumberingMode.ToString().ToUpperInvariant(), r.ArchivedAt is not null);
    public static BranchResponse Map(Branch b) => new(b.Id, b.RestaurantId, b.Name, b.ReviewUrl, b.ArchivedAt is not null);
}
