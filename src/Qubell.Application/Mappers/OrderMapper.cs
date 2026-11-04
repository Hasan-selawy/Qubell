using Qubell.Application.ApiModels.OrderDtos;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;
using Riok.Mapperly.Abstractions;
namespace Qubell.Application.Mappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class OrderMapper
{
    public static partial OrderResponse Map(Order order);
    private static string MapStatus(OrderStatus status) => status.ToString().ToUpperInvariant();
}
