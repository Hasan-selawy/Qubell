using System.Text.Json.Serialization;

namespace Qubell.Application.ApiModels.GuestDtos;

public sealed record GuestResponse(Guid OrderId, int Number, string Status, long Revision, string RestaurantName, string? ReviewUrl, string? VapidPublicKey = null, int? OrdersAhead = null, [property: JsonIgnore] Guid? BranchId = null, string? SocialUrl = null);
