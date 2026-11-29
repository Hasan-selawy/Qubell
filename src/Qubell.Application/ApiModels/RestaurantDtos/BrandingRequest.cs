namespace Qubell.Application.ApiModels.RestaurantDtos;

public sealed record BrandingRequest(string PrimaryColor, string? SecondaryColor, string DefaultLanguage = "Ar", string? KitchenScene = null);
