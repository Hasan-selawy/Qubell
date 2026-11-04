namespace Qubell.Infrastructure.Abstractions;

/// <summary>Restaurant scope for global query filters. Admin and migrator bypass the filter.</summary>
public interface ICurrentTenant
{
    Guid? RestaurantId { get; }

    bool BypassTenantFilter { get; }
}
