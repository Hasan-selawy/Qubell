using FluentValidation;
using Qubell.Application.ApiModels.GuestDtos;
namespace Qubell.Application.Validators;

public sealed class BranchAccessRequestValidator : AbstractValidator<BranchAccessRequest>
{
    public BranchAccessRequestValidator()
    {
        RuleFor(x => x.RestaurantId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
    }
}
