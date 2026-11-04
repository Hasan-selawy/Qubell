namespace Qubell.Application.Services.Abstractions;

public interface ICurrentTenant
{
    Guid? RestaurantId { get; }
    bool IsAdminHost { get; }
}
