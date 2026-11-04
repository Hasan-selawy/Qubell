using FluentValidation;
using Qubell.Application.ApiModels.AuthDtos;
namespace Qubell.Application.Validators;

public sealed class TwoFactorRequestValidator : AbstractValidator<TwoFactorRequest>
{ public TwoFactorRequestValidator() { RuleFor(x => x.Identifier).NotEmpty().MaximumLength(256); RuleFor(x => x.Password).NotEmpty().MaximumLength(1024); RuleFor(x => x.Code).Matches("^[0-9]{6}$"); } }
