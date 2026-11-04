namespace Qubell.Application.Options;

public sealed class PushOptions
{
    public string? PublicKey { get; set; }

    public string? PrivateKey { get; set; }

    public string? Subject { get; set; }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(PublicKey)
        && !string.IsNullOrWhiteSpace(PrivateKey)
        && !string.IsNullOrWhiteSpace(Subject);
}
