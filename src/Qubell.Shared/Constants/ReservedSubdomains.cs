namespace Qubell.Shared.Constants;

/// <summary>Host labels that must never be used as restaurant slugs.</summary>
public static class ReservedSubdomains
{
    public static readonly HashSet<string> All = new(StringComparer.Ordinal)
    {
        "www",
        "admin",
        "api",
        "app",
        "static",
        "assets",
        "cdn",
        "mail",
        "smtp",
        "status",
        "support",
        "help",
        "docs",
        "staging",
        "stg",
        "dev",
        "test",
    };

    public static bool IsReserved(string? slug) =>
        !string.IsNullOrEmpty(slug) && All.Contains(slug);
}
