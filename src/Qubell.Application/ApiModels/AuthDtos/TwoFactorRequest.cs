using System;
namespace Qubell.Application.ApiModels.AuthDtos;

public sealed record TwoFactorRequest(string Identifier, string Password, string Code);
