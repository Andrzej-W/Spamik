namespace Spamik.Core.Security;

/// <summary>Encrypts data so that only the current Windows user on this computer can read it.</summary>
internal interface IUserDataProtector
{
    byte[] Protect(byte[] data);

    /// <summary>Returns <see langword="null"/> when the data comes from another user or computer.</summary>
    byte[]? Unprotect(byte[] data);
}
