namespace Qubell.Application.ApiModels.GuestDtos;

public sealed record BranchAccessRequest(Guid RestaurantId, Guid BranchId);
