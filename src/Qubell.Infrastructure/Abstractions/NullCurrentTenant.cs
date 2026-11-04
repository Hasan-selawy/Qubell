namespace Qubell.Infrastructure.Abstractions;

/// <summary>Default tenant for design-time, migrator, and tests until the API supplies one.</summary>
public sealed class NullCurrentTenant : ICurrentTenant
{
    public Guid? RestaurantId => null;

    public bool BypassTenantFilter => true;
}
