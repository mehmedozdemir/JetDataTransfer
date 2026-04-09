using JetDataTransfer.Domain.Interfaces;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;

namespace JetDataTransfer.Infrastructure.Security;

/// <summary>
/// Encrypts/decrypts sensitive strings using Windows DPAPI (current user scope).
/// The encrypted data is tied to the current Windows user account — safe for local storage.
/// </summary>
[SupportedOSPlatform("windows")]
public class CredentialProtector : ICredentialProtector
{
    public string Encrypt(string plainText)
    {
        if (string.IsNullOrEmpty(plainText)) return string.Empty;
        var bytes = Encoding.UTF8.GetBytes(plainText);
        var encrypted = ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(encrypted);
    }

    public string Decrypt(string cipherText)
    {
        if (string.IsNullOrEmpty(cipherText)) return string.Empty;
        var bytes = Convert.FromBase64String(cipherText);
        var decrypted = ProtectedData.Unprotect(bytes, null, DataProtectionScope.CurrentUser);
        return Encoding.UTF8.GetString(decrypted);
    }
}
