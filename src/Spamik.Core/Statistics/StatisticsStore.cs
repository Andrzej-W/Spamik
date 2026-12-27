using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Spamik.Core.Security;
using Spamik.Core.Storage;

namespace Spamik.Core.Statistics;

/// <summary>Daily numbers of messages matched by each rule. Every message is counted once per rule.</summary>
internal sealed partial class StatisticsStore
{
    /// <summary>Longest reported period. It is also much longer than the age of stored messages.</summary>
    public const int RetentionDays = 90;

    private const string Purpose = "statistics";

    private readonly JsonFile<StatisticsFile> file;
    private readonly KeyVault vault;
    private readonly TimeProvider time;
    private readonly ILogger logger;
    private readonly Lock gate = new();
    private readonly Dictionary<int, Dictionary<DateOnly, int>> counts;
    private Dictionary<int, Dictionary<string, DateOnly>>? counted;

    public StatisticsStore(DataPaths paths, KeyVault vault, TimeProvider time, ILogger<StatisticsStore> logger)
    {
        file = new JsonFile<StatisticsFile>(paths.Statistics, StoreJsonContext.Files.StatisticsFile, logger);
        this.vault = vault;
        this.time = time;
        this.logger = logger;
        counts = file.Load()?.DailyCounts ?? [];
    }

    public event EventHandler? Changed;

    private DateOnly Today => DateOnly.FromDateTime(time.GetLocalNow().DateTime);

    /// <summary>Returns the number of matches in the given number of days, including today.</summary>
    public int Count(int ruleNumber, int days)
    {
        lock (gate)
        {
            var first = Today.AddDays(1 - days);
            return counts.TryGetValue(ruleNumber, out var daily)
                ? daily.Where(day => day.Key >= first).Sum(day => day.Value)
                : 0;
        }
    }

    public DateOnly? GetLastMatch(int ruleNumber)
    {
        lock (gate)
        {
            return counts.TryGetValue(ruleNumber, out var daily) && daily.Count > 0 ? daily.Keys.Max() : null;
        }
    }

    /// <summary>Counts matches, skipping those that were registered by an earlier check.</summary>
    public void Register(IEnumerable<(int RuleNumber, string MessageKey)> matches)
    {
        lock (gate)
        {
            var today = Today;
            var registered = counted ??= LoadCounted();
            var isChanged = false;
            foreach (var (ruleNumber, messageKey) in matches)
            {
                if (!registered.TryGetValue(ruleNumber, out var messages))
                {
                    registered[ruleNumber] = messages = [];
                }

                if (!messages.TryAdd(messageKey, today))
                {
                    continue;
                }

                if (!counts.TryGetValue(ruleNumber, out var daily))
                {
                    counts[ruleNumber] = daily = [];
                }

                daily[today] = daily.GetValueOrDefault(today) + 1;
                isChanged = true;
            }

            if (!isChanged)
            {
                return;
            }

            RemoveOld(today.AddDays(1 - RetentionDays));
            Save();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Resets the statistics of rules. Works also when the data is locked, because rules can be edited then.</summary>
    public void Remove(IReadOnlyCollection<int> ruleNumbers)
    {
        lock (gate)
        {
            foreach (var number in ruleNumbers)
            {
                counts.Remove(number);
            }

            if (vault.State == VaultState.Unlocked)
            {
                counted ??= LoadCounted();
                foreach (var number in ruleNumbers)
                {
                    counted.Remove(number);
                }

                Save();
            }
            else
            {
                var stored = file.Load() ?? new StatisticsFile();
                file.Save(stored with
                {
                    DailyCounts = counts,
                    RulesToForget = [.. stored.RulesToForget.Union(ruleNumbers)],
                });
            }
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Forgets which messages were counted. Used when the encryption key is replaced.</summary>
    public void ForgetCountedMessages()
    {
        lock (gate)
        {
            counted = [];
            Save();
        }
    }

    private void RemoveOld(DateOnly first)
    {
        foreach (var daily in counts.Values)
        {
            foreach (var day in daily.Keys.Where(day => day < first).ToList())
            {
                daily.Remove(day);
            }
        }

        foreach (var messages in counted!.Values)
        {
            foreach (var key in messages.Where(message => message.Value < first).Select(message => message.Key).ToList())
            {
                messages.Remove(key);
            }
        }
    }

    private void Save()
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(counted!, StoreJsonContext.Compact.RegisteredMatches);
        file.Save(new StatisticsFile { DailyCounts = counts, CountedMessages = vault.Encrypt(json, Purpose) });
    }

    private Dictionary<int, Dictionary<string, DateOnly>> LoadCounted()
    {
        if (file.Load() is not { CountedMessages: { } encrypted } stored)
        {
            return [];
        }

        try
        {
            var json = vault.Decrypt(encrypted, Purpose);
            var messages = JsonSerializer.Deserialize(json, StoreJsonContext.Compact.RegisteredMatches) ?? [];
            foreach (var number in stored.RulesToForget)
            {
                messages.Remove(number);
            }

            return messages;
        }
        catch (Exception exception) when (exception is CryptographicException or JsonException)
        {
            LogUnreadable(exception);
            return [];
        }
    }

    [LoggerMessage(LogLevel.Warning, "The list of counted messages cannot be decrypted")]
    private partial void LogUnreadable(Exception exception);
}
