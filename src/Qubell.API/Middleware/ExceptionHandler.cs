using Microsoft.EntityFrameworkCore;
using Npgsql;
using Qubell.Shared.Common;
namespace Qubell.API.Middleware;

public sealed partial class ExceptionHandler(RequestDelegate next, ILogger<ExceptionHandler> logger)
{
    [LoggerMessage(Level = LogLevel.Error, Message = "Request failed with exception type {ExceptionType}")]
    private static partial void LogFailure(ILogger logger, string exceptionType);
    public async Task InvokeAsync(HttpContext context)
    {
        try { await next(context); }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { }
        catch (Exception exception) when (!context.Response.HasStarted)
        {
            var conflict = exception is DbUpdateConcurrencyException || exception is DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } };
            // Never log exception messages: database details may contain tokens or subscription endpoints.
            if (!conflict) { LogFailure(logger, exception.GetType().Name); }
            context.Response.StatusCode = conflict ? 409 : 500;
            await context.Response.WriteAsJsonAsync(new ResponseModel<object>(false, null, new(conflict ? "data.conflict" : "server.error", conflict ? "The data changed. Refresh and retry." : "Unexpected error."), context.TraceIdentifier), context.RequestAborted);
        }
    }
}
