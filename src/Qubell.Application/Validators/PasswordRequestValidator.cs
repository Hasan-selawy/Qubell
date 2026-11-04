using FluentValidation;
using Qubell.Application.ApiModels.AdminDtos;
namespace Qubell.Application.Validators;

public sealed class PasswordRequestValidator : AbstractValidator<PasswordRequest> { public PasswordRequestValidator() { RuleFor(x => x.Password).SetValidator(new PasswordValueValidator()); } }
