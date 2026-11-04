using System;
namespace Qubell.Application.ApiModels.AuthDtos;

public sealed record AccountResponse(Guid Id, string Kind, string? Name, Guid? BranchId = null);
