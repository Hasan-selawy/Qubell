using Qubell.Application.ApiModels.OrderDtos;
using Qubell.Infrastructure.Models;
using Riok.Mapperly.Abstractions;
namespace Qubell.Application.Mappers;
[Mapper]
public static partial class OrderMapper
{
    public static OrderResponse Map(Order o) => new(o.Id,o.BranchId,o.Run,o.Number,o.Status.ToString().ToUpperInvariant(),o.Revision,o.QueueSequence,o.CreatedAt,o.ReadyAt,o.CollectedAt,o.CancelledAt);
}
