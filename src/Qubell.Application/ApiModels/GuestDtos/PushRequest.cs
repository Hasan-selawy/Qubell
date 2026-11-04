namespace Qubell.Application.ApiModels.GuestDtos;

public sealed record PushRequest(string Endpoint, string P256dh, string Auth, string Language = "Ar");
