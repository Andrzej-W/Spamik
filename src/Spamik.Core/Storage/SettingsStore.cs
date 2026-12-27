using Microsoft.Extensions.Logging;
using Spamik.Core.Model;

namespace Spamik.Core.Storage;

/// <summary>Holds the current settings and writes every change to the disk.</summary>
internal sealed class SettingsStore
{
    private readonly JsonFile<AppSettings> file;
    private readonly Lock gate = new();
    private volatile AppSettings current;

    public SettingsStore(DataPaths paths, ILogger<SettingsStore> logger)
    {
        file = new JsonFile<AppSettings>(paths.Settings, StoreJsonContext.Files.AppSettings, logger);
        current = (file.Load() ?? new AppSettings()).Validated();
    }

    public event EventHandler? Changed;

    public AppSettings Current => current;

    public void Update(Func<AppSettings, AppSettings> change)
    {
        lock (gate)
        {
            var updated = change(current).Validated();
            if (updated == current)
            {
                return;
            }

            file.Save(updated);
            current = updated;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Changes one account. Does nothing when the account was deleted in the meantime.</summary>
    public void UpdateAccount(Guid accountId, Func<MailAccount, MailAccount> change) =>
        Update(settings => settings with
        {
            Accounts = [.. settings.Accounts.Select(account => account.Id == accountId ? change(account) : account)],
        });

    /// <summary>Writes the settings again, so that the backup file does not keep the previous content.</summary>
    public void OverwriteBackup()
    {
        lock (gate)
        {
            file.Save(current);
        }
    }
}
