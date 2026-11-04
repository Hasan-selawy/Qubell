using System;
namespace Qubell.Application.ApiModels.AuthDtos;

public sealed record LoginResponse(bool RequiresTwoFactor, AccountResponse? Account);
