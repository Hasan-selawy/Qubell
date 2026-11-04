using FluentValidation;
using Qubell.Application.ApiModels.OrderDtos;
namespace Qubell.Application.Validators;

public sealed class ResetRunRequestValidator : AbstractValidator<ResetRunRequest> { public ResetRunRequestValidator() { RuleFor(x => x.ExpectedRun).GreaterThan(0); } }
