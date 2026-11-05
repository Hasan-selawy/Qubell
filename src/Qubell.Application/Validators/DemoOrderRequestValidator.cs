using FluentValidation;
using Qubell.Application.ApiModels.OrderDtos;
namespace Qubell.Application.Validators;

public sealed class DemoOrderRequestValidator : AbstractValidator<DemoOrderRequest>
{
    public DemoOrderRequestValidator() { RuleFor(x => x.Number).GreaterThan(0); RuleFor(x => x.Key).NotEmpty(); }
}
