namespace Qubell.Application.ApiModels.RestaurantDtos;

public sealed record LogoResponse(byte[] Content, string ContentType, string Hash);
