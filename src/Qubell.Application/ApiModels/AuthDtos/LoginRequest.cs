using System;
namespace Qubell.Application.ApiModels.AuthDtos;

public sealed record LoginRequest(string Identifier, string Password);
