using FluentValidation;
using Qubell.Application.ApiModels.BranchDtos;
using Qubell.Application.ApiModels.RestaurantDtos;
using Qubell.Shared.Constants;
using Qubell.Shared.Utilities;
namespace Qubell.Application.Validators;

public sealed class BrandingRequestValidator : AbstractValidator<BrandingRequest> { public BrandingRequestValidator() { RuleFor(x => x.PrimaryColor).NotEmpty().Matches("^#[a-fA-F0-9]{6}$"); RuleFor(x => x.SecondaryColor).Matches("^#[a-fA-F0-9]{6}$").When(x => x.SecondaryColor != null); RuleFor(x => x.DefaultLanguage).Must(x => x is "Ar" or "En"); RuleFor(x => x.KitchenScene).Must(x => x is "GRILL" or "COFFEE" or "BAKERY" or "JUICE").When(x => x.KitchenScene != null); } }
