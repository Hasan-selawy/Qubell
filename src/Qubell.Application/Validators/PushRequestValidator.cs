using FluentValidation;
using Qubell.Application.ApiModels.GuestDtos;
namespace Qubell.Application.Validators;

public sealed class PushRequestValidator : AbstractValidator<PushRequest>
{
    public PushRequestValidator()
    {
        RuleFor(x => x.Endpoint).NotEmpty().MaximumLength(2048).Must(ValidEndpoint);
        RuleFor(x => x.P256dh).NotEmpty().MaximumLength(100).Must(x => Decode(x) is { Length: 65 } bytes && bytes[0] == 4);
        RuleFor(x => x.Auth).NotEmpty().MaximumLength(32).Must(x => Decode(x) is { Length: 16 });
        RuleFor(x => x.Language).Must(x => x is "Ar" or "En");
    }
    private static bool ValidEndpoint(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme != "https" || !string.IsNullOrEmpty(uri.UserInfo) || uri.Authority.Contains(':') || !string.IsNullOrEmpty(uri.Fragment)) { return false; }
        var host = uri.IdnHost;
        return host.Equals("fcm.googleapis.com", StringComparison.OrdinalIgnoreCase) || host.Equals("android.googleapis.com", StringComparison.OrdinalIgnoreCase) || Suffix(host, "push.apple.com") || Suffix(host, "push.services.mozilla.com") || Suffix(host, "notify.windows.com");
    }
    private static bool Suffix(string host, string domain) => host.Equals(domain, StringComparison.OrdinalIgnoreCase) || host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase);
    private static byte[]? Decode(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('-' or '_'))) { return null; }
        var encoded = value.Replace('-', '+').Replace('_', '/');
        try { return Convert.FromBase64String(encoded.PadRight((encoded.Length + 3) / 4 * 4, '=')); } catch (FormatException) { return null; }
    }
}
