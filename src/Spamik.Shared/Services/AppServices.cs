using Microsoft.Extensions.Logging;
using Spamik.Core.Mail;
using Spamik.Core.Model;
using Spamik.Core.Processing;
using Spamik.Core.Rules;
using Spamik.Core.Security;
using Spamik.Core.Statistics;
using Spamik.Core.Storage;

namespace Spamik.Shared.Services;

/// <summary>Creates and connects all parts of the application that do not depend on the user interface.</summary>
internal sealed class AppServices : IAsyncDisposable
{
    public AppServices(
        AppIdentity identity, string dataFolder, IMailboxConnector? connector = null, IUserDataProtector? protector = null)
    {
        var time = TimeProvider.System;
        Identity = identity;
        Paths = new DataPaths(dataFolder);
        Log = new FileLog(Paths.Logs);
        Settings = new SettingsStore(Paths, Log.CreateLogger<SettingsStore>());
        Vault = new KeyVault(Settings, protector ?? new DpapiProtector());
        Statistics = new StatisticsStore(Paths, Vault, time, Log.CreateLogger<StatisticsStore>());
        Rules = new RuleStore(Paths, Statistics, time, Log.CreateLogger<RuleStore>());
        History = new HistoryStore(Paths, Vault, time, Log.CreateLogger<HistoryStore>());
        Mail = new MailCacheStore(Paths, Vault, Log.CreateLogger<MailCacheStore>());
        Connector = connector ?? new ImapConnector();
        Checker = new SpamChecker(
            Settings, Vault, Rules, Statistics, History, Mail, Connector, time, Log.CreateLogger<SpamChecker>());
        Scheduler = new CheckScheduler(Checker, Settings, Vault, time, Log.CreateLogger<CheckScheduler>());
        Autostart = new AutostartService(Settings, identity);
    }

    public AppIdentity Identity { get; }

    public DataPaths Paths { get; }

    public FileLog Log { get; }

    public SettingsStore Settings { get; }

    public KeyVault Vault { get; }

    public StatisticsStore Statistics { get; }

    public RuleStore Rules { get; }

    public HistoryStore History { get; }

    public MailCacheStore Mail { get; }

    public IMailboxConnector Connector { get; }

    public SpamChecker Checker { get; }

    public CheckScheduler Scheduler { get; }

    public AutostartService Autostart { get; }

    /// <summary>Returns downloaded messages of all accounts, or nothing when the data is locked.</summary>
    public IReadOnlyList<StoredMessage> GetStoredMessages() => Vault.State != VaultState.Unlocked
        ? []
        : [.. Settings.Current.Accounts.SelectMany(account => Enum.GetValues<MailFolderKind>()
            .SelectMany(kind => Mail.Get(account.Id)[kind].Messages)
            .Select(message => new StoredMessage(account.Name, message)))];

    /// <summary>Starts a check in the background. Errors are visible in the status of each account.</summary>
    public void RequestCheck() => _ = Task.Run(() => Checker.CheckAsync(CheckScope.NewMessages, CancellationToken.None));

    public async ValueTask DisposeAsync()
    {
        await Scheduler.DisposeAsync().ConfigureAwait(false);
        Checker.Dispose();
        Vault.Dispose();
        Log.Dispose();
    }
}

internal sealed record StoredMessage(string AccountName, MailHeader Header);
