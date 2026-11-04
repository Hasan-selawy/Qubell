using System.Text.RegularExpressions;

namespace Qubell.Shared.Utilities;

/// <summary>Restaurant subdomain slug rules (permanent once QR codes are printed).</summary>
public static partial class SlugRules
{
    /// <summary>Postgres CHECK and app validation share this pattern.</summary>
    public const string Pattern = "^[a-z0-9][a-z0-9-]{1,38}[a-z0-9]$";

    public static bool IsValid(string? slug) =>
        !string.IsNullOrEmpty(slug) && SlugRegex().IsMatch(slug);

    [GeneratedRegex(Pattern)]
    private static partial Regex SlugRegex();
}
