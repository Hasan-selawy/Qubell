using FluentValidation;
using Qubell.Application.ApiModels.OrderDtos;
namespace Qubell.Application.Validators;

public sealed class CreateOrderRequestValidator : AbstractValidator<CreateOrderRequest> { public CreateOrderRequestValidator() { RuleFor(x => x.Number).GreaterThan(0).When(x => x.Number.HasValue); } }
