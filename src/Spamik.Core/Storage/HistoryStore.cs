using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Spamik.Core.Model;
using Spamik.Core.Security;

namespace Spamik.Core.Storage;

/// <summary>Encrypted list of messages deleted by the application.</summary>
internal sealed partial class HistoryStore
{
    public const int RetentionDays = 90;

    private const string Purpose = "history";

    private readonly JsonFile<EncryptedFile> file;
    private readonly KeyVault vault;
    private readonly TimeProvider time;
    private readonly ILogger logger;
    private readonly Lock gate = new();
    private IReadOnlyList<DeletedMessage>? entries;

    public HistoryStore(DataPaths paths, KeyVault vault, TimeProvider time, ILogger<HistoryStore> logger)
    {
        file = new JsonFile<EncryptedFile>(paths.History, StoreJsonContext.Files.EncryptedFile, logger);
        this.vault = vault;
        this.time = time;
        this.logger = logger;
    }

    public event EventHandler? Changed;

    public IReadOnlyList<DeletedMessage> GetAll()
    {
        lock (gate)
        {
            return entries ??= Load();
        }
    }

    public void Add(IReadOnlyCollection<DeletedMessage> deleted)
    {
        if (deleted.Count == 0)
        {
            return;
        }

        lock (gate)
        {
            var oldest = time.GetUtcNow().AddDays(-RetentionDays);
            Save([.. (entries ?? Load()).Where(entry => entry.DeletedAt >= oldest), .. deleted]);
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Clear()
    {
        lock (gate)
        {
            entries = [];
            file.Delete();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Save(IReadOnlyList<DeletedMessage> updated)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(updated, StoreJsonContext.Compact.History);
        file.Save(new EncryptedFile(vault.Encrypt(json, Purpose)));
        entries = updated;
    }

    private IReadOnlyList<DeletedMessage> Load()
    {
        if (file.Load() is not { } encrypted)
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize(vault.Decrypt(encrypted.Data, Purpose), StoreJsonContext.Compact.History) ?? [];
        }
        catch (Exception exception) when (exception is CryptographicException or FormatException or JsonException)
        {
            LogUnreadable(exception);
            return [];
        }
    }

    [LoggerMessage(LogLevel.Error, "The deletion history cannot be decrypted")]
    private partial void LogUnreadable(Exception exception);
}
