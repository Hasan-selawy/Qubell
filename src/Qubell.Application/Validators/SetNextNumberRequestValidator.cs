using FluentValidation;
using Qubell.Application.ApiModels.OrderDtos;
namespace Qubell.Application.Validators;

public sealed class SetNextNumberRequestValidator : AbstractValidator<SetNextNumberRequest>
{
    public SetNextNumberRequestValidator()
    {
        RuleFor(x => x.ExpectedRun).GreaterThan(0);
        RuleFor(x => x.NextNumber).InclusiveBetween(1, 999_999_999);
    }
}
