using Qubell.Application.ApiModels.GuestDtos;
using Qubell.Application.Validators;
using Shouldly;
using Xunit;
namespace Qubell.UnitTests.Guests;

public sealed class PushValidatorTests
{
    [Theory]
    [InlineData("https://localhost/private")]
    [InlineData("http://fcm.googleapis.com/send")]
    [InlineData("https://fcm.googleapis.com.attacker.test/send")]
    [InlineData("https://fcm.googleapis.com:444/send")]
    public async Task Untrusted_push_endpoints_rejected(string endpoint)
    {
        var request = new PushRequest(endpoint, "bad", "bad"); (await new PushRequestValidator().ValidateAsync(request, TestContext.Current.CancellationToken)).IsValid.ShouldBeFalse();
    }
}
