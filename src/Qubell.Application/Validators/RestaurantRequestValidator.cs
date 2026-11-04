using FluentValidation;
using Qubell.Application.ApiModels.BranchDtos;
using Qubell.Application.ApiModels.RestaurantDtos;
using Qubell.Shared.Constants;
using Qubell.Shared.Utilities;
namespace Qubell.Application.Validators;

public sealed class RestaurantRequestValidator : AbstractValidator<RestaurantRequest> { public RestaurantRequestValidator() { RuleFor(x => x.Name).NotEmpty().MaximumLength(120); RuleFor(x => x.OwnerId).NotEmpty(); RuleFor(x => x.Slug).Must(s => SlugRules.IsValid(s) && !ReservedSubdomains.All.Contains(s)); RuleFor(x => x.TimeZone).Must(ValidZone); } private static bool ValidZone(string value) { try { return TimeZoneInfo.TryConvertIanaIdToWindowsId(value, out _) && TimeZoneInfo.FindSystemTimeZoneById(value) is not null; } catch (TimeZoneNotFoundException) { return false; } } }
