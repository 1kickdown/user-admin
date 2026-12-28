using System.Security.Cryptography;
using System.Text;

namespace UserAdmin.Services;

public static class SecureToken
{
    private const int Bytes = 32;

    public static string New() => Convert.ToHexString(RandomNumberGenerator.GetBytes(Bytes));

    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

}