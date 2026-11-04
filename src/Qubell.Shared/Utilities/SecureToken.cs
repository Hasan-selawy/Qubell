using System.Security.Cryptography;
namespace Qubell.Shared.Utilities;

public static class SecureToken
{
    public static string Create() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
}
