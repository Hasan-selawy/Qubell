using System.Net;
using Lib.Net.Http.WebPush;
using Lib.Net.Http.WebPush.Authentication;
using Microsoft.Extensions.Options;
using Qubell.Infrastructure.Integrations.WebPush.Abstractions;

namespace Qubell.Infrastructure.Integrations.WebPush;

public sealed class WebPushSender : IWebPushSender
{
    private readonly PushServiceClient _client;
    private readonly WebPushVapidOptions _options;

    public WebPushSender(HttpClient httpClient, IOptions<WebPushVapidOptions> options)
    {
        _options = options.Value;
        _client = new PushServiceClient(httpClient);
        if (_options.IsConfigured)
        {
            _client.DefaultAuthentication = new VapidAuthentication(_options.PublicKey!, _options.PrivateKey!)
            {
                Subject = _options.Subject!,
            };
        }
    }

    public async Task<WebPushSendResult> SendAsync(WebPushTarget target, string payloadJson, WebPushSendOptions options, CancellationToken ct)
    {
        if (!_options.IsConfigured)
        {
            return WebPushOutcomes.Classify(null);
        }

        var subscription = new PushSubscription
        {
            Endpoint = target.Endpoint,
            Keys = new Dictionary<string, string>
            {
                ["p256dh"] = target.P256dh,
                ["auth"] = target.Auth,
            },
        };
        var message = new PushMessage(payloadJson)
        {
            Topic = options.Topic,
            TimeToLive = options.TtlSeconds,
            Urgency = PushMessageUrgency.High,
        };

        try
        {
            await _client.RequestPushMessageDeliveryAsync(subscription, message, ct);
            return WebPushOutcomes.Classify((int)HttpStatusCode.Created);
        }
        catch (PushServiceClientException ex)
        {
            return WebPushOutcomes.Classify((int)ex.StatusCode);
        }
        catch (HttpRequestException ex)
        {
            return WebPushOutcomes.Classify(ex.StatusCode.HasValue ? (int)ex.StatusCode.Value : null);
        }
        catch (Exception)
        {
            return WebPushOutcomes.Classify(null);
        }
    }
}
