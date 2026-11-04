using FluentValidation;
using Qubell.Application.ApiModels.RestaurantDtos;
using Qubell.Application.ApiModels.BranchDtos;
using Qubell.Shared.Utilities;
using Qubell.Shared.Constants;
namespace Qubell.Application.Validators;
public sealed class BrandingRequestValidator : AbstractValidator<BrandingRequest> { public BrandingRequestValidator() { RuleFor(x => x.PrimaryColor).NotEmpty().Matches("^#[a-fA-F0-9]{6}$"); RuleFor(x => x.SecondaryColor).Matches("^#[a-fA-F0-9]{6}$").When(x => x.SecondaryColor != null); RuleFor(x => x.DefaultLanguage).Must(x => x is "Ar" or "En"); }  }
