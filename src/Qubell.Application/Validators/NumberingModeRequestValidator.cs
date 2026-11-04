using FluentValidation;
using Qubell.Application.ApiModels.BranchDtos;
using Qubell.Application.ApiModels.RestaurantDtos;
using Qubell.Shared.Constants;
using Qubell.Shared.Utilities;
namespace Qubell.Application.Validators;

public sealed class NumberingModeRequestValidator : AbstractValidator<NumberingModeRequest> { public NumberingModeRequestValidator() { RuleFor(x => x.Mode).Must(x => x is "AUTO" or "MANUAL"); } }
