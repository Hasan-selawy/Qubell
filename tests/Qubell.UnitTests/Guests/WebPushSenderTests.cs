using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Qubell.Infrastructure.Integrations.WebPush;
using Shouldly;
using Xunit;
namespace Qubell.UnitTests.Guests;

public sealed class WebPushSenderTests
{
    [Fact]
    public async Task Real_VAPID_pair_signs_and_encrypts_a_push_request()
    {
        var ct = TestContext.Current.CancellationToken;
        using var signing = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var recipient = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var signingKey = signing.ExportParameters(true); var recipientKey = recipient.ExportParameters(false);
        var handler = new CaptureHandler(); using var http = new HttpClient(handler);
        var sender = new WebPushSender(http, Options.Create(new WebPushVapidOptions { PublicKey = Public(signingKey), PrivateKey = Encode(signingKey.D!), Subject = "mailto:admin@example.com" }));
        var result = await sender.SendAsync(new("https://fcm.googleapis.com/send/test", Public(recipientKey), Encode(RandomNumberGenerator.GetBytes(16))), "{\"kind\":\"ORDER_READY\"}", new(60, "order"), ct);
        result.Kind.ShouldBe(WebPushOutcomeKind.Accepted);
        handler.Authorization.ShouldContain("vapid"); handler.Encoding.ShouldContain("aes128gcm");
        handler.Body.Length.ShouldBeGreaterThan(100);
        Encoding.UTF8.GetString(handler.Body).ShouldNotContain("ORDER_READY");
    }
    private static string Public(ECParameters key) => Encode(new byte[] { 4 }.Concat(key.Q.X!).Concat(key.Q.Y!).ToArray());
    private static string Encode(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    private sealed class CaptureHandler : HttpMessageHandler
    {
        public string Authorization { get; private set; } = "";
        public string Encoding { get; private set; } = "";
        public byte[] Body { get; private set; } = [];
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Authorization = request.Headers.Authorization?.ToString() ?? "";
            Encoding = string.Join(",", request.Content!.Headers.ContentEncoding);
            Body = await request.Content.ReadAsByteArrayAsync(cancellationToken);
            return new(HttpStatusCode.Created);
        }
    }
}
