namespace Qubell.Shared.Common;

public sealed record ServiceError(string Code, string Message, IReadOnlyDictionary<string, string[]>? Fields = null);
