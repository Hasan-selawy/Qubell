using FluentValidation;
using Qubell.Application.ApiModels.OrderDtos;
namespace Qubell.Application.Validators;

public sealed class OrderListRequestValidator : AbstractValidator<OrderListRequest> { public OrderListRequestValidator() { RuleFor(x => x.Page).InclusiveBetween(1, 1000000); RuleFor(x => x.PageSize).InclusiveBetween(1, 100); RuleFor(x => x.Status).Must(x => x is null or "PREPARING" or "READY" or "COLLECTED" or "CANCELLED"); } }
