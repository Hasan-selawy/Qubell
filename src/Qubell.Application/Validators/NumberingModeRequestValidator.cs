using FluentValidation;
using Qubell.Application.ApiModels.RestaurantDtos;
using Qubell.Application.ApiModels.BranchDtos;
using Qubell.Shared.Utilities;
using Qubell.Shared.Constants;
namespace Qubell.Application.Validators;
public sealed class NumberingModeRequestValidator : AbstractValidator<NumberingModeRequest> { public NumberingModeRequestValidator() { RuleFor(x => x.Mode).Must(x => x is "AUTO" or "MANUAL"); }  }
