using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Qubell.Application.ApiModels.RestaurantDtos;
using Qubell.Application.Services;
using Qubell.Application.Services.Abstractions;
using Qubell.Application.Validators;
using Qubell.Infrastructure.Integrations.Images.Abstractions;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;
using Qubell.Infrastructure.Repositories.Abstractions;
using Qubell.Infrastructure.UnitOfWork.Abstractions;
using Qubell.Shared.Common;
using Shouldly;
using Xunit;
namespace Qubell.UnitTests.Restaurants;

public sealed class RestaurantServiceTests
{
    [Fact]
    public async Task Owner_must_belong_to_current_restaurant()
    {
        var ct = TestContext.Current.CancellationToken; var user = Substitute.For<ICurrentUser>(); user.Kind.Returns("Owner"); user.UserId.Returns(Guid.NewGuid());
        var tenant = Substitute.For<ICurrentTenant>(); tenant.RestaurantId.Returns(Guid.NewGuid()); var uow = Substitute.For<IUnitOfWork>();
        var service = new RestaurantService(Substitute.For<IRestaurantRepository>(), Substitute.For<IAccountRepository>(), user, tenant, uow, Substitute.For<IServiceProvider>(), Substitute.For<IImageNormalizer>(), new FakeTimeProvider(), Microsoft.Extensions.Options.Options.Create(new Qubell.Application.Options.AppOptions()));
        (await service.GetAsync(ct)).ErrorType.ShouldBe(ErrorType.Forbidden); await uow.DidNotReceive().CommitAsync(ct);
    }

    [Fact]
    public async Task Branding_saves_kitchen_scene_and_keeps_it_when_omitted()
    {
        var ct = TestContext.Current.CancellationToken; var (service, restaurant, _) = Owner();
        (await service.BrandingAsync(new BrandingRequest("#123456", null, "Ar", "COFFEE"), ct)).Data!.KitchenScene.ShouldBe("COFFEE");
        restaurant.KitchenScene.ShouldBe(KitchenScene.Coffee);
        (await service.BrandingAsync(new BrandingRequest("#654321", null, "En"), ct)).Data!.KitchenScene.ShouldBe("COFFEE");
    }
    [Fact]
    public async Task Public_branding_links_the_current_logo_only_when_one_exists()
    {
        var ct = TestContext.Current.CancellationToken; var (service, restaurant, restaurants) = Owner();
        (await service.PublicAsync(restaurant.Slug, ct)).Data!.LogoUrl.ShouldBeNull();
        restaurants.LogoHashAsync(restaurant.Id, false, ct).Returns(new byte[] { 0xab, 0x01 });
        var branding = (await service.PublicAsync(restaurant.Slug, ct)).Data!;
        branding.LogoUrl.ShouldBe($"/api/v1/public/logos/{restaurant.Id}/ab01");
        branding.KitchenScene.ShouldBe("GRILL");
    }
    [Fact]
    public async Task Admin_brands_any_restaurant_and_is_audited()
    {
        var ct = TestContext.Current.CancellationToken; var (service, restaurant, restaurants, accounts, uow) = Admin(adminHost: true);
        restaurants.LogoHashAsync(restaurant.Id, true, ct).Returns(new byte[] { 0xcd });
        var saved = (await service.AdminBrandingAsync(restaurant.Id, new BrandingRequest("#E3263E", "#F7E21A", "Ar", "GRILL"), ct)).Data!;
        saved.PrimaryColor.ShouldBe("#e3263e"); saved.LogoUrl.ShouldBe($"/api/v1/public/logos/{restaurant.Id}/cd");
        restaurant.SecondaryColor.ShouldBe("#f7e21a");
        accounts.Received(1).Audit(Arg.Is<AdminAuditLog>(log => log.Action == "restaurant.branding" && log.EntityId == restaurant.Id));
        await uow.Received(1).CommitAsync(ct);
    }
    [Fact]
    public async Task Admin_branding_needs_the_admin_scope_and_validates()
    {
        var ct = TestContext.Current.CancellationToken;
        var (offScope, restaurant, _, _, uow) = Admin(adminHost: false);
        (await offScope.AdminBrandingAsync(restaurant.Id, new BrandingRequest("#e3263e", null), ct)).ErrorType.ShouldBe(ErrorType.Forbidden);
        (await offScope.AdminSaveLogoAsync(restaurant.Id, new LogoRequest([0x89]), ct)).ErrorType.ShouldBe(ErrorType.Forbidden);
        await uow.DidNotReceive().CommitAsync(ct);
        var (admin, _, _, _, _) = Admin(adminHost: true);
        (await admin.AdminBrandingAsync(restaurant.Id, new BrandingRequest("#e3263e", null, "Ar", "SUSHI"), ct)).ErrorType.ShouldBe(ErrorType.Validation);
        (await admin.AdminBrandingAsync(Guid.NewGuid(), new BrandingRequest("#e3263e", null), ct)).ErrorType.ShouldBe(ErrorType.NotFound);
    }
    [Fact]
    public async Task Owner_cannot_use_the_admin_branding_paths()
    {
        var ct = TestContext.Current.CancellationToken; var (service, restaurant, _) = Owner();
        (await service.AdminBrandingAsync(restaurant.Id, new BrandingRequest("#e3263e", null), ct)).ErrorType.ShouldBe(ErrorType.Forbidden);
        (await service.AdminSaveLogoAsync(restaurant.Id, new LogoRequest([0x89]), ct)).ErrorType.ShouldBe(ErrorType.Forbidden);
    }
    private static (RestaurantService Service, Restaurant Restaurant, IRestaurantRepository Restaurants, IAccountRepository Accounts, IUnitOfWork Uow) Admin(bool adminHost)
    {
        var restaurant = new Restaurant { Id = Guid.NewGuid(), Name = "Crispy Chicken", Slug = "crispy-chicken" };
        var user = Substitute.For<ICurrentUser>(); user.Kind.Returns("Admin"); user.UserId.Returns(Guid.NewGuid());
        var tenant = Substitute.For<ICurrentTenant>(); tenant.IsAdminHost.Returns(adminHost);
        var accounts = Substitute.For<IAccountRepository>(); var uow = Substitute.For<IUnitOfWork>();
        var restaurants = Substitute.For<IRestaurantRepository>(); restaurants.FindAsync(restaurant.Id, true, Arg.Any<CancellationToken>()).Returns(restaurant);
        var services = new ServiceCollection().AddSingleton<IValidator<BrandingRequest>, BrandingRequestValidator>().BuildServiceProvider();
        return (new RestaurantService(restaurants, accounts, user, tenant, uow, services, Substitute.For<IImageNormalizer>(), new FakeTimeProvider(), Microsoft.Extensions.Options.Options.Create(new Qubell.Application.Options.AppOptions())), restaurant, restaurants, accounts, uow);
    }
    private static (RestaurantService Service, Restaurant Restaurant, IRestaurantRepository Restaurants) Owner()
    {
        var restaurant = new Restaurant { Id = Guid.NewGuid(), Name = "Beit Salma", Slug = "beit-salma" };
        var user = Substitute.For<ICurrentUser>(); user.Kind.Returns("Owner"); user.UserId.Returns(Guid.NewGuid());
        var tenant = Substitute.For<ICurrentTenant>(); tenant.RestaurantId.Returns(restaurant.Id);
        var accounts = Substitute.For<IAccountRepository>(); accounts.BelongsAsync(Arg.Any<Guid>(), restaurant.Id, Arg.Any<CancellationToken>()).Returns(true);
        var restaurants = Substitute.For<IRestaurantRepository>(); restaurants.FindAsync(restaurant.Id, false, Arg.Any<CancellationToken>()).Returns(restaurant);
        var services = new ServiceCollection().AddSingleton<IValidator<BrandingRequest>, BrandingRequestValidator>().BuildServiceProvider();
        return (new RestaurantService(restaurants, accounts, user, tenant, Substitute.For<IUnitOfWork>(), services, Substitute.For<IImageNormalizer>(), new FakeTimeProvider(), Microsoft.Extensions.Options.Options.Create(new Qubell.Application.Options.AppOptions())), restaurant, restaurants);
    }
}
