using FluentValidation;
using Qubell.Application.ApiModels.BranchDtos;
using Qubell.Application.ApiModels.RestaurantDtos;
using Qubell.Shared.Constants;
using Qubell.Shared.Utilities;
namespace Qubell.Application.Validators;

public sealed class ReviewUrlRequestValidator : AbstractValidator<ReviewUrlRequest> { public ReviewUrlRequestValidator() { RuleFor(x => x.ReviewUrl).MaximumLength(2048).Must(x => x is null || Uri.TryCreate(x, UriKind.Absolute, out var uri) && uri.Scheme == "https" && string.IsNullOrEmpty(uri.UserInfo)); } }
