using FluentValidation;
using Qubell.Application.ApiModels.GuestDtos;
namespace Qubell.Application.Validators;

public sealed class BranchLookupRequestValidator : AbstractValidator<BranchLookupRequest>
{
    public BranchLookupRequestValidator()
    {
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.Number).Must(n => Normalize(n) is not null).WithMessage("Enter a valid receipt number.");
    }
    public static int? Normalize(string? value)
    {
        var normalized = new string((value ?? "").Trim().Select(c => c is >= '\u0660' and <= '\u0669' ? (char)('0' + c - '\u0660') : c is >= '\u06f0' and <= '\u06f9' ? (char)('0' + c - '\u06f0') : c).ToArray());
        return normalized.Length is > 0 and <= 10 && normalized.All(char.IsAsciiDigit) && int.TryParse(normalized, out var number) && number > 0 ? number : null;
    }
}
