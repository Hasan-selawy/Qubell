namespace Qubell.Application.Services.Abstractions;

public interface ICleanupService
{
    Task RunAsync(CancellationToken ct);
}
