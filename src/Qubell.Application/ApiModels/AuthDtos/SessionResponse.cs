using System;
namespace Qubell.Application.ApiModels.AuthDtos;

public sealed record SessionResponse(Guid Id, Guid UserId, string Kind, Guid? BranchId, DateTimeOffset ExpiresAt);
