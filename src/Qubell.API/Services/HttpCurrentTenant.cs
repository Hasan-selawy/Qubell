namespace Qubell.API.Services;

public sealed class HttpCurrentTenant : Qubell.Infrastructure.Abstractions.ICurrentTenant, Qubell.Application.Services.Abstractions.ICurrentTenant
{
    public Guid? RestaurantId { get; set; }
    public bool IsAdminHost { get; set; }
    public bool BypassTenantFilter => false;
}
