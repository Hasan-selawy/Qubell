namespace Qubell.Application.ApiModels.BranchDtos;

public sealed record BranchResponse(Guid Id, Guid RestaurantId, string Name, string? ReviewUrl, bool Archived, string? SocialUrl);
