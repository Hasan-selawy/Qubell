using System.Security.Cryptography;
using System.Text;
namespace Qubell.Shared.Utilities;

public static class Sha256
{
    public static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
}
