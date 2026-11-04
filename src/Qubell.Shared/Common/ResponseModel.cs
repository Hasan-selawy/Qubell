namespace Qubell.Shared.Common;

public sealed record ResponseModel<T>(bool IsSuccess, T? Data, ServiceError? Error, string TraceId);
