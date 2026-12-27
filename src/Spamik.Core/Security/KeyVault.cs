using System.Security.Cryptography;
using System.Text;
using Spamik.Core.Model;
using Spamik.Core.Storage;

namespace Spamik.Core.Security;

internal enum VaultState
{
    /// <summary>The user has not set a password yet.</summary>
    NotConfigured,

    /// <summary>Windows cannot decrypt the key, so the user has to enter the password.</summary>
    Locked,
    Unlocked,
}

/// <summary>
/// Encrypts confidential data with AES-256-GCM. The data key is random and is stored twice: encrypted with a key
/// derived from the user's password and encrypted by Windows, which allows the application to start unattended.
/// </summary>
internal sealed class KeyVault(
    SettingsStore settings, IUserDataProtector protector, int iterations = KeyVault.DefaultIterations) : IDisposable
{
    public const int MinPasswordLength = 8;

    /// <summary>Makes every attempt to guess the password slow.</summary>
    public const int DefaultIterations = 600_000;

    private const int KeySize = 32;
    private const int SaltSize = 16;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private const byte FormatVersion = 1;
    private const string KeyPurpose = "data-key";

    private readonly Lock gate = new();
    private volatile byte[]? dataKey;

    public event EventHandler? StateChanged;

    public VaultState State => settings.Current.Security is null
        ? VaultState.NotConfigured
        : dataKey is null ? VaultState.Locked : VaultState.Unlocked;

    /// <summary>Unlocks the vault without asking for the password. Works only on the original Windows account.</summary>
    public bool TryUnlockWithWindows()
    {
        if (settings.Current.Security?.WindowsProtectedKey is not { } protectedKey
            || !TryDecodeBase64(protectedKey, out var encoded)
            || protector.Unprotect(encoded) is not { Length: KeySize } key)
        {
            return false;
        }

        SetKey(key);
        return true;
    }

    /// <summary>Unlocks the vault with the password and remembers the key for the current Windows account.</summary>
    public bool TryUnlock(string password)
    {
        if (settings.Current.Security is not { } security)
        {
            return false;
        }

        if (!TryDecodeBase64(security.Salt, out var salt))
        {
            return false;
        }

        var passwordKey = DeriveKey(password, salt, security.Iterations);
        try
        {
            var key = Decrypt(passwordKey, security.PasswordProtectedKey, KeyPurpose);
            settings.Update(current => current with
            {
                Security = security with { WindowsProtectedKey = Convert.ToBase64String(protector.Protect(key)) },
            });
            SetKey(key);
            return true;
        }
        catch (CryptographicException)
        {
            return false;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(passwordKey);
        }
    }

    /// <summary>
    /// Creates a new data key. Everything encrypted before becomes unreadable, so the caller has to remove it.
    /// </summary>
    public void Create(string password)
    {
        var key = RandomNumberGenerator.GetBytes(KeySize);
        SaveKey(key, password);
        SetKey(key);
    }

    /// <summary>Protects the current data key with a new password. Encrypted data does not change.</summary>
    public void ChangePassword(string newPassword) => SaveKey(GetKey(), newPassword);

    /// <param name="data">Data to encrypt.</param>
    /// <param name="purpose">
    /// Name of the place where the data is stored. Data moved to another place cannot be decrypted.
    /// </param>
    public string Encrypt(ReadOnlySpan<byte> data, string purpose) => Encrypt(GetKey(), data, purpose);

    public byte[] Decrypt(string encrypted, string purpose) => Decrypt(GetKey(), encrypted, purpose);

    public string EncryptText(string text, string purpose) => Encrypt(Encoding.UTF8.GetBytes(text), purpose);

    public string DecryptText(string encrypted, string purpose) => Encoding.UTF8.GetString(Decrypt(encrypted, purpose));

    public void Dispose()
    {
        lock (gate)
        {
            CryptographicOperations.ZeroMemory(dataKey);
            dataKey = null;
        }
    }

    private static byte[] DeriveKey(string password, byte[] salt, int iterations) =>
        Rfc2898DeriveBytes.Pbkdf2(
            password.Normalize(NormalizationForm.FormC), salt, iterations, HashAlgorithmName.SHA512, KeySize);

    /// <summary>Result layout: version, nonce, authentication tag, encrypted data.</summary>
    private static string Encrypt(byte[] key, ReadOnlySpan<byte> data, string purpose)
    {
        var result = new byte[1 + NonceSize + TagSize + data.Length];
        result[0] = FormatVersion;
        var nonce = result.AsSpan(1, NonceSize);
        RandomNumberGenerator.Fill(nonce);

        using var aes = new AesGcm(key, TagSize);
        aes.Encrypt(
            nonce,
            data,
            result.AsSpan(1 + NonceSize + TagSize),
            result.AsSpan(1 + NonceSize, TagSize),
            Encoding.UTF8.GetBytes(purpose));
        return Convert.ToBase64String(result);
    }

    private static byte[] Decrypt(byte[] key, string encrypted, string purpose)
    {
        if (!TryDecodeBase64(encrypted, out var source)
            || source.Length < 1 + NonceSize + TagSize
            || source[0] != FormatVersion)
        {
            throw new CryptographicException("The encrypted data has an unknown format.");
        }

        var result = new byte[source.Length - 1 - NonceSize - TagSize];
        using var aes = new AesGcm(key, TagSize);
        aes.Decrypt(
            source.AsSpan(1, NonceSize),
            source.AsSpan(1 + NonceSize + TagSize),
            source.AsSpan(1 + NonceSize, TagSize),
            result,
            Encoding.UTF8.GetBytes(purpose));
        return result;
    }

    private static bool TryDecodeBase64(string text, out byte[] data)
    {
        try
        {
            data = Convert.FromBase64String(text);
            return true;
        }
        catch (FormatException)
        {
            data = [];
            return false;
        }
    }

    private void SaveKey(byte[] key, string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var passwordKey = DeriveKey(password, salt, iterations);
        try
        {
            settings.Update(current => current with
            {
                Security = new SecuritySettings
                {
                    Iterations = iterations,
                    Salt = Convert.ToBase64String(salt),
                    PasswordProtectedKey = Encrypt(passwordKey, key, KeyPurpose),
                    WindowsProtectedKey = Convert.ToBase64String(protector.Protect(key)),
                },
            });

            // Without this the key protected with the previous password would stay in the backup file.
            settings.OverwriteBackup();
        }
        finally
        {
            CryptographicOperations.ZeroMemory(passwordKey);
        }
    }

    private byte[] GetKey() => dataKey ?? throw new InvalidOperationException("The vault is locked.");

    private void SetKey(byte[] key)
    {
        lock (gate)
        {
            dataKey = key;
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
    }
}
