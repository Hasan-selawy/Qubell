using Npgsql;

namespace Qubell.NotificationWorker.Services;

public sealed partial class OutboxListener(IConfiguration configuration, OutboxWakeSignal wake, ILogger<OutboxListener> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var connectionString = configuration.GetConnectionString("Qubell");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            LogMissingConnection(logger);
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = new NpgsqlConnection(connectionString);
                await connection.OpenAsync(stoppingToken);
                connection.Notification += (_, args) =>
                {
                    if (string.Equals(args.Channel, "outbox", StringComparison.Ordinal))
                    {
                        wake.Wake();
                    }
                };
                await using (var listen = new NpgsqlCommand("LISTEN outbox", connection))
                {
                    await listen.ExecuteNonQueryAsync(stoppingToken);
                }

                LogListening(logger);
                while (!stoppingToken.IsCancellationRequested)
                {
                    await connection.WaitAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                LogDisconnected(logger, ex);
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Outbox listener disabled: ConnectionStrings:Qubell is missing.")]
    private static partial void LogMissingConnection(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Listening for outbox notifications.")]
    private static partial void LogListening(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "Outbox listener disconnected; retrying.")]
    private static partial void LogDisconnected(ILogger logger, Exception ex);
}
