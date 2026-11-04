using Qubell.Infrastructure.Models;
namespace Qubell.Infrastructure.Repositories.Abstractions;

public interface IGuestLinkRepository { Task<GuestLink?> ResolveAsync(Guid restaurantId, byte[] hash, DateTimeOffset now, CancellationToken ct); }
