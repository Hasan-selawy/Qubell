namespace Qubell.Application.ApiModels.RestaurantDtos;

public sealed record RestaurantRequest(string Name, string Slug, Guid OwnerId, string TimeZone = "UTC");
