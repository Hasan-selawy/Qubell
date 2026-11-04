namespace Qubell.Infrastructure.Models;

/// <summary>The branch's single shared login. It represents the branch, never a person.</summary>
public sealed class BranchAccount
{
    public Guid BranchId { get; set; }

    public Guid RestaurantId { get; set; }

    public Guid UserId { get; set; }

    /// <summary>Short login typed on the restaurant subdomain; stored user name is {slug}.{login}.</summary>
    public string LoginName { get; set; } = "";

    public DateTimeOffset PasswordRotatedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
