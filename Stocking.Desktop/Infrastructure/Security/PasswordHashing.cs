using System.Security.Cryptography;
using System.Text;

namespace Stocking.Desktop.Infrastructure.Security;

public static class PasswordHashing
{
    public static string ComputeSha256(string input)
    {
        var bytes = Encoding.UTF8.GetBytes(input);
        using var sha = SHA256.Create();
        var hash = sha.ComputeHash(bytes);
        return Convert.ToHexString(hash);
    }
}
