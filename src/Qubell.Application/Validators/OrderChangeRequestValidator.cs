using FluentValidation;
using Qubell.Application.ApiModels.OrderDtos;
namespace Qubell.Application.Validators;

public sealed class OrderChangeRequestValidator : AbstractValidator<OrderChangeRequest> { public OrderChangeRequestValidator() { RuleFor(x => x.ExpectedRevision).GreaterThanOrEqualTo(0); } }
