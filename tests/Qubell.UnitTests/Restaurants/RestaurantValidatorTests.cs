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
    [Theory]
    [InlineData(null, true)]
    [InlineData("GRILL", true)]
    [InlineData("COFFEE", true)]
    [InlineData("BAKERY", true)]
    [InlineData("JUICE", true)]
    [InlineData("grill", false)]
    [InlineData("SUSHI", false)]
    public async Task Kitchen_scene_validated(string? scene, bool valid) => (await new BrandingRequestValidator().ValidateAsync(new BrandingRequest("#123456", null, "Ar", scene), TestContext.Current.CancellationToken)).IsValid.ShouldBe(valid);
}
