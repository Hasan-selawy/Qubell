using FluentValidation;
namespace Qubell.Application.Validators;

public sealed class PasswordValueValidator : AbstractValidator<string>
{
    public PasswordValueValidator() { RuleFor(x => x).NotEmpty().MinimumLength(12).MaximumLength(128).Matches("[a-z]").Matches("[A-Z]").Matches("[0-9]").Matches("[^a-zA-Z0-9]"); }
}
