namespace Qubell.Application.Services.Abstractions;

public interface ICookieSession
{
    Task SignInAsync(Guid sessionId, DateTimeOffset expiresAt, CancellationToken ct);
    Task SignOutAsync(CancellationToken ct);
}
