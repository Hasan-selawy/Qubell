using FluentValidation;
using Qubell.Application.ApiModels.AuthDtos;
namespace Qubell.Application.Validators;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{ public LoginRequestValidator() { RuleFor(x => x.Identifier).NotEmpty().MaximumLength(256); RuleFor(x => x.Password).NotEmpty().MaximumLength(1024); } }
