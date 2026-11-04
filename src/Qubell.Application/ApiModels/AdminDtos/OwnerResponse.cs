namespace Qubell.Application.ApiModels.AdminDtos;

public sealed record OwnerResponse(Guid Id, string? Login, string? Name, bool Disabled);
