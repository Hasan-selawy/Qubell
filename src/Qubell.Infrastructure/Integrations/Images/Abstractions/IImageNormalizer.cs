namespace Qubell.Infrastructure.Integrations.Images.Abstractions;

public interface IImageNormalizer { Task<byte[]?> NormalizeAsync(byte[] content, CancellationToken ct); }
