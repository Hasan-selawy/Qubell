using System.Security.Cryptography;
using FluentValidation;
using Microsoft.Extensions.Options;
using Qubell.Application.ApiModels.RestaurantDtos;
using Qubell.Application.Mappers;
using Qubell.Application.Options;
using Qubell.Application.Services.Abstractions;
using Qubell.Infrastructure.Integrations.Images.Abstractions;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;
using Qubell.Infrastructure.Repositories.Abstractions;
using Qubell.Infrastructure.UnitOfWork.Abstractions;
using Qubell.Shared.Common;
namespace Qubell.Application.Services;

public sealed class RestaurantService(IRestaurantRepository restaurants, IAccountRepository accounts, ICurrentUser current,
    ICurrentTenant tenant, IUnitOfWork uow, IServiceProvider services, IImageNormalizer images, TimeProvider clock, IOptions<AppOptions> app) : IRestaurantService
{
    private bool Admin => tenant.IsAdminHost && current.Kind == "Admin";
    private async Task<bool> OwnerAsync(CancellationToken ct) => current.Kind == "Owner" && current.UserId is { } userId && tenant.RestaurantId is { } rid && await accounts.BelongsAsync(userId, rid, ct);
    private async Task<ServiceResult<T>?> ValidateAsync<R, T>(R request, CancellationToken ct) => await ServiceValidation.CheckAsync<R, T>(request, Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<IValidator<R>>(services), ct);
    public async Task<ServiceResult<IReadOnlyList<RestaurantResponse>>> ListAsync(CancellationToken ct)
    {
        if (!Admin) { return ServiceResult<IReadOnlyList<RestaurantResponse>>.Fail(ErrorType.Forbidden, "auth.forbidden", "Access denied."); }
        var list = new List<RestaurantResponse>();
        foreach (var r in await restaurants.ListAdminAsync(ct)) { list.Add(RestaurantMapper.Map(r) with { LogoUrl = await LogoUrlAsync(r, ct) }); }
        return ServiceResult<IReadOnlyList<RestaurantResponse>>.Success(list);
    }
    public async Task<ServiceResult<RestaurantResponse>> CreateAsync(RestaurantRequest request, CancellationToken ct)
    {
        if (!Admin) { return Denied(); }
        if (await ValidateAsync<RestaurantRequest, RestaurantResponse>(request, ct) is { } invalid) { return invalid; }
        if (await accounts.FindAsync(request.OwnerId, ct) is not { Kind: AccountKind.Owner, DisabledAt: null }) { return Missing(); }
        if (await restaurants.SlugTakenAsync(request.Slug, ct)) { return ServiceResult<RestaurantResponse>.Fail(ErrorType.Conflict, "restaurant.slug_taken", "Slug unavailable."); }
        var restaurant = new Restaurant { Id = Guid.CreateVersion7(), Name = request.Name, Slug = request.Slug, TimeZone = request.TimeZone };
        restaurants.Add(restaurant); restaurants.AddOwner(new RestaurantOwner { RestaurantId = restaurant.Id, UserId = request.OwnerId }); Audit("restaurant.create", restaurant.Id);
        await uow.CommitAsync(ct); return ServiceResult<RestaurantResponse>.Success(RestaurantMapper.Map(restaurant));
    }
    public async Task<ServiceResult<RestaurantResponse>> UpdateAsync(Guid id, UpdateRestaurantRequest request, CancellationToken ct)
    {
        if (!Admin) { return Denied(); }
        if (await ValidateAsync<UpdateRestaurantRequest, RestaurantResponse>(request, ct) is { } invalid) { return invalid; }
        if (await restaurants.FindAsync(id, true, ct) is not { } restaurant) { return Missing(); }
        restaurant.Name = request.Name; restaurant.TimeZone = request.TimeZone; Audit("restaurant.update", id);
        await uow.CommitAsync(ct); return ServiceResult<RestaurantResponse>.Success(RestaurantMapper.Map(restaurant));
    }
    public async Task<ServiceResult<RestaurantResponse>> ArchiveAsync(Guid id, bool archive, CancellationToken ct)
    {
        if (!Admin) { return Denied(); }
        if (await restaurants.FindAsync(id, true, ct) is not { } restaurant) { return Missing(); }
        restaurant.ArchivedAt = archive ? clock.GetUtcNow() : null; Audit(archive ? "restaurant.archive" : "restaurant.restore", id);
        await uow.CommitAsync(ct); return ServiceResult<RestaurantResponse>.Success(RestaurantMapper.Map(restaurant));
    }
    public async Task<ServiceResult<RestaurantResponse>> NumberingAsync(Guid id, NumberingModeRequest request, CancellationToken ct)
    {
        if (!Admin) { return Denied(); }
        if (await ValidateAsync<NumberingModeRequest, RestaurantResponse>(request, ct) is { } invalid) { return invalid; }
        if (await restaurants.FindAsync(id, true, ct) is not { } restaurant) { return Missing(); }
        restaurant.OrderNumberingMode = request.Mode == "AUTO" ? OrderNumberingMode.Auto : OrderNumberingMode.Manual; Audit("restaurant.numbering", id);
        await uow.CommitAsync(ct); return ServiceResult<RestaurantResponse>.Success(RestaurantMapper.Map(restaurant));
    }
    public async Task<ServiceResult<RestaurantResponse>> GetAsync(CancellationToken ct)
    {
        if (!await OwnerAsync(ct)) { return Denied(); }
        var r = await restaurants.FindAsync(tenant.RestaurantId!.Value, false, ct);
        return r is null ? Missing() : ServiceResult<RestaurantResponse>.Success(RestaurantMapper.Map(r) with { LogoUrl = await LogoUrlAsync(r, ct) });
    }
    public async Task<ServiceResult<RestaurantResponse>> BrandingAsync(BrandingRequest request, CancellationToken ct)
    {
        if (!await OwnerAsync(ct)) { return Denied(); }
        if (await ValidateAsync<BrandingRequest, RestaurantResponse>(request, ct) is { } invalid) { return invalid; }
        if (await restaurants.FindAsync(tenant.RestaurantId!.Value, false, ct) is not { } r) { return Missing(); }
        ApplyBranding(r, request);
        await uow.CommitAsync(ct); return ServiceResult<RestaurantResponse>.Success(RestaurantMapper.Map(r));
    }
    public async Task<ServiceResult<RestaurantResponse>> AdminBrandingAsync(Guid id, BrandingRequest request, CancellationToken ct)
    {
        if (!Admin) { return Denied(); }
        if (await ValidateAsync<BrandingRequest, RestaurantResponse>(request, ct) is { } invalid) { return invalid; }
        if (await restaurants.FindAsync(id, true, ct) is not { } r) { return Missing(); }
        ApplyBranding(r, request); Audit("restaurant.branding", id);
        await uow.CommitAsync(ct); return ServiceResult<RestaurantResponse>.Success(RestaurantMapper.Map(r) with { LogoUrl = await LogoUrlAsync(r, ct) });
    }
    private static void ApplyBranding(Restaurant r, BrandingRequest request)
    {
        r.PrimaryColor = request.PrimaryColor.ToLowerInvariant(); r.SecondaryColor = request.SecondaryColor?.ToLowerInvariant(); r.DefaultLanguage = Enum.Parse<Language>(request.DefaultLanguage);
        if (request.KitchenScene is { } scene) { r.KitchenScene = Enum.Parse<KitchenScene>(scene, ignoreCase: true); }
    }
    // Content-addressed, so a new upload changes the URL and caches never serve a stale logo.
    private async Task<string?> LogoUrlAsync(Restaurant r, CancellationToken ct) =>
        await restaurants.LogoHashAsync(r.Id, Admin, ct) is { Length: > 0 } hash ? $"{app.Value.TenantPrefix(r.Slug)}/api/v1/public/logos/{r.Id}/{Convert.ToHexStringLower(hash)}" : null;
    public async Task<ServiceResult<RestaurantResponse>> PublicAsync(string slug, CancellationToken ct)
    {
        if (tenant.RestaurantId is not { } rid || await restaurants.FindAsync(rid, false, ct) is not { ArchivedAt: null } r || r.Slug != slug) { return Missing(); }
        return ServiceResult<RestaurantResponse>.Success(RestaurantMapper.Map(r) with { LogoUrl = await LogoUrlAsync(r, ct) });
    }
    public async Task<ServiceResult<LogoResponse>> SaveLogoAsync(LogoRequest request, CancellationToken ct)
    {
        if (!await OwnerAsync(ct)) { return ServiceResult<LogoResponse>.Fail(ErrorType.Forbidden, "auth.forbidden", "Access denied."); }
        return await StoreLogoAsync(tenant.RestaurantId!.Value, request, null, ct);
    }
    public async Task<ServiceResult<LogoResponse>> AdminSaveLogoAsync(Guid id, LogoRequest request, CancellationToken ct)
    {
        if (!Admin) { return ServiceResult<LogoResponse>.Fail(ErrorType.Forbidden, "auth.forbidden", "Access denied."); }
        if (await restaurants.FindAsync(id, true, ct) is null) { return ServiceResult<LogoResponse>.Fail(ErrorType.NotFound, "restaurant.not_found", "Not found."); }
        return await StoreLogoAsync(id, request, "restaurant.logo", ct);
    }
    private async Task<ServiceResult<LogoResponse>> StoreLogoAsync(Guid restaurantId, LogoRequest request, string? auditAction, CancellationToken ct)
    {
        if (await ValidateAsync<LogoRequest, LogoResponse>(request, ct) is { } invalid) { return invalid; }
        var content = await images.NormalizeAsync(request.Content, ct);
        if (content is null) { return ServiceResult<LogoResponse>.Fail(ErrorType.Validation, "logo.invalid", "Use a PNG or JPEG image, at most 4096 pixels per side."); }
        var logo = await restaurants.LogoAsync(restaurantId, Admin, ct);
        if (logo is null) { logo = new RestaurantLogo { RestaurantId = restaurantId }; restaurants.AddLogo(logo); }
        logo.Content = content; logo.Sha256 = SHA256.HashData(content); logo.ContentType = "image/png"; logo.Width = 512; logo.Height = 512;
        if (auditAction is not null) { Audit(auditAction, restaurantId); }
        await uow.CommitAsync(ct); return ServiceResult<LogoResponse>.Success(new(content, logo.ContentType, Convert.ToHexStringLower(logo.Sha256)));
    }
    public async Task<ServiceResult<LogoResponse>> LogoAsync(Guid restaurantId, string hash, CancellationToken ct)
    {
        if (tenant.RestaurantId != restaurantId || await restaurants.LogoAsync(restaurantId, false, ct) is not { } logo || !string.Equals(Convert.ToHexStringLower(logo.Sha256), hash, StringComparison.Ordinal)) { return ServiceResult<LogoResponse>.Fail(ErrorType.NotFound, "logo.not_found", "Not found."); }
        return ServiceResult<LogoResponse>.Success(new(logo.Content, logo.ContentType, hash));
    }
    private void Audit(string action, Guid id) => accounts.Audit(new AdminAuditLog { ActorUserId = current.UserId!.Value, Action = action, EntityType = "restaurant", EntityId = id, CreatedAt = clock.GetUtcNow() });
    private static ServiceResult<RestaurantResponse> Missing() => ServiceResult<RestaurantResponse>.Fail(ErrorType.NotFound, "restaurant.not_found", "Not found.");
    private static ServiceResult<RestaurantResponse> Denied() => ServiceResult<RestaurantResponse>.Fail(ErrorType.Forbidden, "auth.forbidden", "Access denied.");
}
