using Microsoft.AspNetCore.Identity;
using Qubell.Infrastructure.Models.Enums;

namespace Qubell.Infrastructure.Models;

public sealed class AppUser : IdentityUser<Guid>
{
    public AccountKind Kind { get; set; }

    public string? DisplayName { get; set; }

    public DateTimeOffset? DisabledAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
