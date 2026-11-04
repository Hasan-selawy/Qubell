using FluentValidation;
using Qubell.Shared.Common;
namespace Qubell.Application.Services;

public static class ServiceValidation
{
    public static async Task<ServiceResult<T>?> CheckAsync<TRequest, T>(TRequest request, IValidator<TRequest> validator, CancellationToken ct)
    {
        var result = await validator.ValidateAsync(request, ct);
        return result.IsValid ? null : ServiceResult<T>.Fail(ErrorType.Validation, "validation.failed", "Check the supplied fields.", result.Errors.GroupBy(e => e.PropertyName).ToDictionary(g => System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(g.Key), g => g.Select(e => e.ErrorMessage).ToArray()));
    }
}
