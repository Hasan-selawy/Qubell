using FluentValidation;
using Qubell.Application.ApiModels.BranchDtos;
using Qubell.Application.ApiModels.RestaurantDtos;
using Qubell.Shared.Constants;
using Qubell.Shared.Utilities;
namespace Qubell.Application.Validators;

public sealed class ReviewUrlRequestValidator : AbstractValidator<ReviewUrlRequest>
{
    public ReviewUrlRequestValidator()
    {
        RuleFor(x => x.ReviewUrl).MaximumLength(2048).Must(IsHttps);
        RuleFor(x => x.SocialUrl).MaximumLength(2048).Must(IsHttps).When(x => x.SocialUrl != "");
    }

    private static bool IsHttps(string? value) => value is null ||
        (Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps &&
         !string.IsNullOrEmpty(uri.Host) && string.IsNullOrEmpty(uri.UserInfo) && !value.Contains('\\'));
}
