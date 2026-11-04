using Qubell.Application.ApiModels.RestaurantDtos;
using Qubell.Application.Validators;
using Shouldly;
using Xunit;
namespace Qubell.UnitTests.Restaurants;

public sealed class RestaurantValidatorTests
{
    [Theory]
    [InlineData("admin")]
    [InlineData("UpperCase")]
    [InlineData("bad.slug")]
    public async Task Invalid_or_reserved_slug_rejected(string slug) => (await new RestaurantRequestValidator().ValidateAsync(new RestaurantRequest("Name", slug, Guid.NewGuid(), "Asia/Amman"), TestContext.Current.CancellationToken)).IsValid.ShouldBeFalse();
    [Theory]
    [InlineData("AUTO", true)]
    [InlineData("MANUAL", true)]
    [InlineData("auto", false)]
    public async Task Numbering_mode_validated(string mode, bool valid) => (await new NumberingModeRequestValidator().ValidateAsync(new NumberingModeRequest(mode), TestContext.Current.CancellationToken)).IsValid.ShouldBe(valid);
}
