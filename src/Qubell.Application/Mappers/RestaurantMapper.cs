using Qubell.Application.ApiModels.BranchDtos;
using Qubell.Application.ApiModels.RestaurantDtos;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;
using Riok.Mapperly.Abstractions;
namespace Qubell.Application.Mappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class RestaurantMapper
{
    [MapProperty(nameof(Restaurant.ArchivedAt), nameof(RestaurantResponse.Archived))]
    [MapValue(nameof(RestaurantResponse.LogoUrl), null)]
    public static partial RestaurantResponse Map(Restaurant restaurant);
    [MapProperty(nameof(Branch.ArchivedAt), nameof(BranchResponse.Archived))]
    public static partial BranchResponse Map(Branch branch);
    private static bool IsArchived(DateTimeOffset? value) => value.HasValue;
    private static string Mode(OrderNumberingMode value) => value.ToString().ToUpperInvariant();
    private static string Scene(KitchenScene value) => value.ToString().ToUpperInvariant();
}
