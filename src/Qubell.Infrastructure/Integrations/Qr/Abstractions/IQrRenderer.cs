namespace Qubell.Infrastructure.Integrations.Qr.Abstractions;

public interface IQrRenderer { Task<byte[]> RenderAsync(string url, CancellationToken ct); }
