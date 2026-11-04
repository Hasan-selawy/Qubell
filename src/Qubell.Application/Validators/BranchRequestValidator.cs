using FluentValidation;
using Qubell.Application.ApiModels.BranchDtos;
using Qubell.Application.ApiModels.RestaurantDtos;
using Qubell.Shared.Constants;
using Qubell.Shared.Utilities;
namespace Qubell.Application.Validators;

public sealed class BranchRequestValidator : AbstractValidator<BranchRequest> { public BranchRequestValidator() { RuleFor(x => x.RestaurantId).NotEmpty(); RuleFor(x => x.Name).NotEmpty().MaximumLength(120); RuleFor(x => x.Login).NotEmpty().Matches("^[a-zA-Z0-9_-]{1,64}$"); RuleFor(x => x.Password).SetValidator(new PasswordValueValidator()); } }
