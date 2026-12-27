using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Spamik.Core.Model;
using Spamik.Core.Security;

namespace Spamik.Core.Storage;

/// <summary>Encrypted message headers, one file per account.</summary>
internal sealed partial class MailCacheStore(DataPaths paths, KeyVault vault, ILogger<MailCacheStore> logger)
{
    private readonly ConcurrentDictionary<Guid, MailCache> caches = new();

    public MailCache Get(Guid accountId) => caches.GetOrAdd(accountId, Load);

    public void Save(Guid accountId, MailCache cache)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(cache, StoreJsonContext.Compact.MailCache);
        OpenFile(accountId).Save(new EncryptedFile(vault.Encrypt(json, Purpose(accountId))));
        caches[accountId] = cache;
    }

    public void Delete(Guid accountId)
    {
        caches.TryRemove(accountId, out _);
        OpenFile(accountId).Delete();
    }

    private static string Purpose(Guid accountId) => $"mailbox:{accountId:N}";

    private MailCache Load(Guid accountId)
    {
        if (OpenFile(accountId).Load() is not { } encrypted)
        {
            return new MailCache();
        }

        try
        {
            var json = vault.Decrypt(encrypted.Data, Purpose(accountId));
            return JsonSerializer.Deserialize(json, StoreJsonContext.Compact.MailCache) ?? new MailCache();
        }
        catch (Exception exception) when (exception is CryptographicException or FormatException or JsonException)
        {
            // The headers can always be downloaded again.
            LogUnreadable(exception, accountId);
            return new MailCache();
        }
    }

    private JsonFile<EncryptedFile> OpenFile(Guid accountId) =>
        new(paths.Mailbox(accountId), StoreJsonContext.Files.EncryptedFile, logger);

    [LoggerMessage(LogLevel.Warning, "Stored headers of account {AccountId} cannot be decrypted and will be downloaded again")]
    private partial void LogUnreadable(Exception exception, Guid accountId);
}
