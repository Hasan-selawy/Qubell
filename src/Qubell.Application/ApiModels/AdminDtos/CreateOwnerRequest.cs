namespace Qubell.Application.ApiModels.AdminDtos;

public sealed record CreateOwnerRequest(string Login, string Name, string Password);
