using FluentValidation;
using Qubell.Application.ApiModels.RestaurantDtos;
using Qubell.Application.ApiModels.BranchDtos;
using Qubell.Shared.Utilities;
using Qubell.Shared.Constants;
namespace Qubell.Application.Validators;
public sealed class LogoRequestValidator : AbstractValidator<LogoRequest> { public LogoRequestValidator() { RuleFor(x => x.Content).NotEmpty().Must(x => x is { Length: <= 2097152 }); }  }
