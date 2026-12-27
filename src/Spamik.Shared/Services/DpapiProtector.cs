using System.Security.Cryptography;
using Spamik.Core.Security;

namespace Spamik.Shared.Services;

/// <summary>Uses the Windows data protection API, which ties the data to the current user account.</summary>
internal sealed class DpapiProtector : IUserDataProtector
{
    // Keeps other data protected for the same user from being accepted by mistake.
    private static readonly byte[] Entropy = "Spamik data key"u8.ToArray();

    public byte[] Protect(byte[] data) => ProtectedData.Protect(data, Entropy, DataProtectionScope.CurrentUser);

    public byte[]? Unprotect(byte[] data)
    {
        try
        {
            return ProtectedData.Unprotect(data, Entropy, DataProtectionScope.CurrentUser);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
