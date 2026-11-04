using FluentValidation;
using Qubell.Application.ApiModels.AdminDtos;
namespace Qubell.Application.Validators;

public sealed class CreateOwnerRequestValidator : AbstractValidator<CreateOwnerRequest> { public CreateOwnerRequestValidator() { RuleFor(x => x.Login).NotEmpty().MaximumLength(120).Matches("^[a-zA-Z0-9@._-]+$"); RuleFor(x => x.Name).NotEmpty().MaximumLength(120); RuleFor(x => x.Password).SetValidator(new PasswordValueValidator()); } }
