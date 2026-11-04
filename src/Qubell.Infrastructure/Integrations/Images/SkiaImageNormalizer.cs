using Qubell.Infrastructure.Integrations.Images.Abstractions;
using SkiaSharp;
namespace Qubell.Infrastructure.Integrations.Images;

public sealed class SkiaImageNormalizer : IImageNormalizer
{
    public Task<byte[]?> NormalizeAsync(byte[] content, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        using var stream = new SKMemoryStream(content);
        using var codec = SKCodec.Create(stream);
        if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Png or SKEncodedImageFormat.Jpeg) || codec.Info.Width > 4096 || codec.Info.Height > 4096) { return Task.FromResult<byte[]?>(null); }
        using var source = SKBitmap.Decode(codec);
        if (source is null) { return Task.FromResult<byte[]?>(null); }
        using var output = new SKBitmap(512, 512);
        using var canvas = new SKCanvas(output);
        canvas.Clear(SKColors.Transparent);
        float scale = Math.Min(512f / source.Width, 512f / source.Height);
        var w = source.Width * scale; var h = source.Height * scale;
        canvas.DrawBitmap(source, new SKRect((512 - w) / 2, (512 - h) / 2, (512 + w) / 2, (512 + h) / 2), new SKSamplingOptions(SKFilterMode.Linear));
        using var image = SKImage.FromBitmap(output); using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return Task.FromResult<byte[]?>(data.ToArray());
    }
}

