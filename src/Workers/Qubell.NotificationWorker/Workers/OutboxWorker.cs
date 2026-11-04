using Qubell.Application.Options;
using Qubell.Application.Services.Abstractions;
using Qubell.NotificationWorker.Services;

namespace Qubell.NotificationWorker.Workers;

public sealed partial class OutboxWorker(IServiceScopeFactory scopes, OutboxWakeSignal wake, ILogger<OutboxWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        LogStarted(logger);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await wake.WaitAsync(NotificationPolicy.PollInterval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }

            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var dispatch = scope.ServiceProvider.GetRequiredService<IOutboxDispatchService>();
                var processed = await dispatch.ProcessDueAsync(NotificationPolicy.Batch, stoppingToken);
                if (processed > 0)
                {
                    LogProcessed(logger, processed);
                    wake.Wake();
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                LogFailed(logger, ex);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Notification outbox worker started.")]
    private static partial void LogStarted(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Processed {Count} outbox item(s).")]
    private static partial void LogProcessed(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "Outbox processing failed.")]
    private static partial void LogFailed(ILogger logger, Exception ex);
}
