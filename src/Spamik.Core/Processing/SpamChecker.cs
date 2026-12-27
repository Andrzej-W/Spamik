using System.Collections.Concurrent;
using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using Spamik.Core.Mail;
using Spamik.Core.Model;
using Spamik.Core.Rules;
using Spamik.Core.Security;
using Spamik.Core.Statistics;
using Spamik.Core.Storage;

namespace Spamik.Core.Processing;

/// <summary>Downloads message headers, applies the rules and deletes spam when the user has turned that on.</summary>
internal sealed partial class SpamChecker(
    SettingsStore settings,
    KeyVault vault,
    RuleStore rules,
    StatisticsStore statistics,
    HistoryStore history,
    MailCacheStore caches,
    IMailboxConnector connector,
    TimeProvider time,
    ILogger<SpamChecker> logger) : IDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly ConcurrentDictionary<Guid, AccountStatus> statuses = new();

    /// <summary>Raised on any thread when a check starts or ends.</summary>
    public event EventHandler? StatusChanged;

    /// <summary>Raised on any thread when stored messages of an account have changed.</summary>
    public event EventHandler<AccountEventArgs>? MessagesChanged;

    public bool IsRunning { get; private set; }

    public DateTimeOffset? LastFinishedAt { get; private set; }

    public CheckSummary LastSummary { get; private set; } = CheckSummary.Empty;

    public static string GetSecretPurpose(Guid accountId) => $"account:{accountId:N}";

    public AccountStatus? GetStatus(Guid accountId) => statuses.GetValueOrDefault(accountId);

    /// <summary>Checks all active accounts. A call made during another check waits for its end.</summary>
    public async Task<CheckSummary> CheckAsync(CheckScope scope, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (vault.State != VaultState.Unlocked)
            {
                return CheckSummary.Empty;
            }

            SetRunning(true);
            var accounts = settings.Current.Accounts.Where(account => account.IsActive);
            var results = await Task
                .WhenAll(accounts.Select(account => CheckAccountAsync(account, scope, cancellationToken)))
                .ConfigureAwait(false);
            LastSummary = results.Aggregate(CheckSummary.Empty, (total, result) => total + result);
            LastFinishedAt = time.GetLocalNow();
            return LastSummary;
        }
        finally
        {
            SetRunning(false);
            gate.Release();
        }
    }

    /// <summary>Runs an action that must not overlap with a check, such as deleting an account.</summary>
    public async Task RunExclusiveAsync(Action action, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            action();
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>Removes everything stored for an account.</summary>
    public Task DeleteAccountAsync(Guid accountId, CancellationToken cancellationToken) => RunExclusiveAsync(() =>
    {
        settings.Update(current => current with
        {
            Accounts = [.. current.Accounts.Where(account => account.Id != accountId)],
        });
        caches.Delete(accountId);
        statuses.TryRemove(accountId, out _);
    }, cancellationToken);

    /// <summary>
    /// Sets a new password when the old one is lost. Everything protected with the old one is deleted. Rules, daily
    /// statistics and settings are not encrypted, so they stay.
    /// </summary>
    public Task ResetPasswordAsync(string password, CancellationToken cancellationToken) => RunExclusiveAsync(() =>
    {
        foreach (var account in settings.Current.Accounts)
        {
            caches.Delete(account.Id);
        }

        history.Clear();
        settings.Update(current => current with
        {
            Accounts = [.. current.Accounts.Select(account => account with { Secret = null })],
        });
        vault.Create(password);
        statistics.ForgetCountedMessages();
        statuses.Clear();
    }, cancellationToken);

    public void Dispose() => gate.Dispose();

    private static (MailHeader Message, IReadOnlyList<int> Rules)[] FindSpam(
        MailAccount account, MailCache cache, CheckScope scope, RuleBook book) =>
    [
        .. Enum.GetValues<MailFolderKind>()
            .Where(account.IsAnalyzed)
            .SelectMany(kind => cache[kind].Messages)
            .Where(message => scope == CheckScope.AllMessages || !message.IsProcessed)
            .Select(message => (message, RuleMatcher.FindMatches(book, message)))
            .Where(match => match.Item2.Count > 0),
    ];

    /// <summary>
    /// Marks messages as checked, except for spam that could not be deleted. Messages from a folder that is not
    /// analyzed are marked too, so turning the analysis on does not affect messages received earlier.
    /// </summary>
    private static MailCache MarkProcessed(MailCache cache, HashSet<(MailFolderKind Folder, uint Uid)> failed)
    {
        foreach (var kind in Enum.GetValues<MailFolderKind>())
        {
            cache = cache.With(kind, cache[kind] with
            {
                Messages = [.. cache[kind].Messages.Select(message =>
                    message with { IsProcessed = message.IsProcessed || !failed.Contains((kind, message.Uid)) })],
            });
        }

        return cache;
    }

    private async Task<CheckSummary> CheckAccountAsync(
        MailAccount account, CheckScope scope, CancellationToken cancellationToken)
    {
        // Ensures that slow work, such as decryption, does not block the caller.
        await Task.Yield();
        var cache = caches.Get(account.Id);
        var summary = CheckSummary.Empty;
        try
        {
            var session = await ConnectAsync(account, cancellationToken).ConfigureAwait(false);
            await using (session.ConfigureAwait(false))
            {
                var updated = await SynchronizeAsync(session, cache, cancellationToken).ConfigureAwait(false);
                summary = summary with { NewMessages = CountNew(cache, updated) };
                cache = updated;
                summary += await ApplyRulesAsync(account, session, cache, scope, cancellationToken).ConfigureAwait(false);
            }

            statuses[account.Id] = new AccountStatus(time.GetLocalNow());
        }
        catch (MailException exception)
        {
            LogFailed(account.Id, exception.Error, exception.InnerException?.GetType().Name);
            statuses[account.Id] = new AccountStatus(time.GetLocalNow(), exception.Error, exception.InnerException?.Message);
            summary = summary with { FailedAccounts = 1 };
            if (scope == CheckScope.AllMessages)
            {
                // Messages stored on the disk can be counted without the server.
                summary = summary with { MatchedMessages = CountMatches(FindSpam(account, cache, scope, rules.Current)) };
            }
        }
#pragma warning disable CA1031 // One faulty account must not stop the others, and the error is reported to the user.
        catch (Exception exception) when (exception is not OperationCanceledException)
#pragma warning restore CA1031
        {
            LogUnexpected(exception, account.Id);
            statuses[account.Id] = new AccountStatus(time.GetLocalNow(), MailError.Unexpected, exception.Message);
            summary = summary with { FailedAccounts = 1 };
        }

        MessagesChanged?.Invoke(this, new AccountEventArgs(account.Id));
        return summary;
    }

    private async Task<IMailboxSession> ConnectAsync(MailAccount account, CancellationToken cancellationToken)
    {
        string password;
        try
        {
            password = account.Secret is null
                ? throw new MailException(MailError.PasswordMissing, null)
                : vault.DecryptText(account.Secret, GetSecretPurpose(account.Id));
        }
        catch (CryptographicException exception)
        {
            throw new MailException(MailError.PasswordMissing, exception);
        }

        return await connector.ConnectAsync(account, password, cancellationToken).ConfigureAwait(false);
    }

    private async Task<MailCache> SynchronizeAsync(
        IMailboxSession session, MailCache cache, CancellationToken cancellationToken)
    {
        var oldest = time.GetUtcNow().AddDays(-settings.Current.MessageAgeDays);
        foreach (var kind in Enum.GetValues<MailFolderKind>())
        {
            var folder = await session.SynchronizeAsync(kind, cache[kind], oldest, cancellationToken).ConfigureAwait(false);
            cache = cache.With(kind, folder);
        }

        return cache;
    }

    private async Task<CheckSummary> ApplyRulesAsync(
        MailAccount account,
        IMailboxSession session,
        MailCache cache,
        CheckScope scope,
        CancellationToken cancellationToken)
    {
        var spam = FindSpam(account, cache, scope, rules.Current);
        CountMatches(spam);
        var remaining = spam.Select(match => (match.Message.Folder, match.Message.Uid)).ToHashSet();
        var deleted = 0;
        try
        {
            var mode = settings.Current.DeletionMode;
            if (settings.Current.DeleteSpam)
            {
                foreach (var group in spam.GroupBy(match => match.Message.Folder))
                {
                    uint[] uids = [.. group.Select(match => match.Message.Uid)];
                    await session.DeleteAsync(group.Key, cache[group.Key], uids, mode, cancellationToken).ConfigureAwait(false);
                    remaining.RemoveWhere(message => message.Folder == group.Key);
                    cache = cache.With(group.Key, cache[group.Key] with
                    {
                        Messages = [.. cache[group.Key].Messages.Where(message => !uids.Contains(message.Uid))],
                    });
                    deleted += uids.Length;
                    history.Add([.. group.Select(match => CreateHistoryEntry(account, match.Message, match.Rules, mode))]);
                }
            }
            else
            {
                remaining.Clear();
            }
        }
        finally
        {
            // Saved also after an error, because a part of the messages may already be deleted.
            caches.Save(account.Id, MarkProcessed(cache, remaining));
        }

        return new CheckSummary(0, spam.Length, deleted, 0);
    }

    /// <summary>Adds matches to the statistics, which skip those counted before.</summary>
    private int CountMatches((MailHeader Message, IReadOnlyList<int> Rules)[] spam)
    {
        statistics.Register(spam.SelectMany(match => match.Rules.Select(number => (number, match.Message.Key))));
        return spam.Length;
    }

    private DeletedMessage CreateHistoryEntry(
        MailAccount account, MailHeader message, IReadOnlyList<int> matchedRules, DeletionMode mode) => new()
        {
            DeletedAt = time.GetLocalNow(),
            AccountName = account.Name,
            Folder = message.Folder,
            SenderName = message.SenderName,
            SenderAddress = message.SenderAddress,
            Subject = message.Subject,
            ReceivedAt = message.ReceivedAt,
            Rules = matchedRules,
            Mode = mode,
        };

    private static int CountNew(MailCache before, MailCache after) => Enum.GetValues<MailFolderKind>().Sum(kind =>
        after[kind].Messages.Select(message => message.Key).Except(before[kind].Messages.Select(message => message.Key)).Count());

    private void SetRunning(bool value)
    {
        if (IsRunning != value)
        {
            IsRunning = value;
            StatusChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [LoggerMessage(LogLevel.Warning, "Check of account {AccountId} failed: {Error} ({Cause})")]
    private partial void LogFailed(Guid accountId, MailError error, string? cause);

    [LoggerMessage(LogLevel.Error, "Check of account {AccountId} failed unexpectedly")]
    private partial void LogUnexpected(Exception exception, Guid accountId);
}

internal sealed class AccountEventArgs(Guid accountId) : EventArgs
{
    public Guid AccountId { get; } = accountId;
}
