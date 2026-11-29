namespace Qubell.Application.ApiModels.RestaurantDtos;

public sealed record RestaurantResponse(Guid Id, string Name, string Slug, string TimeZone, string? PrimaryColor, string? SecondaryColor, string DefaultLanguage, string OrderNumberingMode, bool Archived, string KitchenScene, string? LogoUrl);
