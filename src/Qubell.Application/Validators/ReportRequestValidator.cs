using FluentValidation;
using Qubell.Application.ApiModels.ReportDtos;
namespace Qubell.Application.Validators;

public sealed class ReportRequestValidator : AbstractValidator<ReportRequest>
{
    public ReportRequestValidator() { RuleFor(x => x.Period).Must(x => x is "Today" or "Last7Days" or "Last30Days"); RuleFor(x => x.BranchId).NotEqual(Guid.Empty).When(x => x.BranchId.HasValue); }
}
