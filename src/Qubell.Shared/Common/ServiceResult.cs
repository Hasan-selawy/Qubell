namespace Qubell.Shared.Common;

[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1000", Justification = "Typed result factories keep service call sites explicit.")]
public sealed record ServiceResult<T>(T? Data, ServiceError? Error = null, ErrorType? ErrorType = null)
{
    public bool IsSuccess => Error is null;
    public static ServiceResult<T> Success(T data) => new(data);
    public static ServiceResult<T> Fail(ErrorType type, string code, string message, IReadOnlyDictionary<string, string[]>? fields = null) => new(default, new(code, message, fields), type);
}

