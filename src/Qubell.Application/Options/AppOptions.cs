namespace Qubell.Application.Options;

public sealed class AppOptions
{
    public string RootDomain { get; set; } = "qubell.store";
    public int PublicHttpsPort { get; set; } = 443;
    public bool SingleHost { get; set; }

    public string TenantPrefix(string slug) => SingleHost ? $"/r/{slug}" : "";

    public string TenantUrl(string slug, string path) => PublicOrigin(SingleHost ? null : slug) + TenantPrefix(slug) + path;

    public string PublicOrigin(string? subdomain = null)
    {
        var host = string.IsNullOrEmpty(subdomain) ? RootDomain : $"{subdomain}.{RootDomain}";
        return PublicHttpsPort is 0 or 443 ? $"https://{host}" : $"https://{host}:{PublicHttpsPort}";
    }
}
