using System.Security.Cryptography;
using System.Text;

namespace NasControl.Services;

/// <summary>
/// Windows DPAPI wrapper. Blobs can only be decrypted by the same Windows user
/// on the same machine (DataProtectionScope.CurrentUser).
/// </summary>
public static class PasswordProtector
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("NasControl/password/v1");

    public static string Protect(string plain)
    {
        var bytes = Encoding.UTF8.GetBytes(plain);
        try
        {
            var blob = ProtectedData.Protect(bytes, Entropy, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(blob);
        }
        finally
        {
            Array.Clear(bytes);
        }
    }

    /// <exception cref="CryptographicException">Blob was made by another user/PC or is damaged.</exception>
    public static string Unprotect(string protectedBase64)
    {
        var bytes = ProtectedData.Unprotect(
            Convert.FromBase64String(protectedBase64), Entropy, DataProtectionScope.CurrentUser);
        try
        {
            return Encoding.UTF8.GetString(bytes);
        }
        finally
        {
            Array.Clear(bytes);
        }
    }
}
