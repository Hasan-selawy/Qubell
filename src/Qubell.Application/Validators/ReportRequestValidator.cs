using FluentValidation;
using Qubell.Application.ApiModels.ReportDtos;

namespace Qubell.Application.Validators;

public sealed class ReportRequestValidator : AbstractValidator<ReportRequest>
{
    public ReportRequestValidator()
    {
        RuleFor(x => x.Period).Must(period => period is "Today" or "Last7Days" or "Last30Days" or "Custom");
        RuleFor(x => x.BranchId).NotEqual(Guid.Empty).When(x => x.BranchId.HasValue);
        RuleFor(x => x.FromDate).Must((request, from) =>
            from is { Year: >= 2 } start && request.ToDate is { Year: <= 9998 } end &&
            end.DayNumber - start.DayNumber is >= 0 and < 90)
            .WithMessage("Choose an inclusive date range of up to 90 days.")
            .When(x => x.Period == "Custom");
    }
}
