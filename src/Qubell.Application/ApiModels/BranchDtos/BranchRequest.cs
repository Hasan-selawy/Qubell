namespace Qubell.Application.ApiModels.BranchDtos;

public sealed record BranchRequest(Guid RestaurantId, string Name, string Login, string Password);
