using QRCoder;
using Qubell.Infrastructure.Integrations.Qr.Abstractions;
namespace Qubell.Infrastructure.Integrations.Qr;

public sealed class QrCoderRenderer : IQrRenderer
{
    public Task<byte[]> RenderAsync(string url, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested(); using var data = QRCodeGenerator.GenerateQrCode(url, QRCodeGenerator.ECCLevel.M); using var code = new PngByteQRCode(data); return Task.FromResult(code.GetGraphic(6));
    }
}
