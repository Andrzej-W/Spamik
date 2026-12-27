using Microsoft.Extensions.Logging;
using Spamik.Core.Model;
using Spamik.Core.Statistics;
using Spamik.Core.Storage;

namespace Spamik.Core.Rules;

/// <summary>Holds spam rules and trusted senders and writes every change to the disk.</summary>
internal sealed class RuleStore
{
    private readonly JsonFile<RuleBook> file;
    private readonly StatisticsStore statistics;
    private readonly TimeProvider time;
    private readonly Lock gate = new();
    private volatile RuleBook current;

    public RuleStore(DataPaths paths, StatisticsStore statistics, TimeProvider time, ILogger<RuleStore> logger)
    {
        file = new JsonFile<RuleBook>(paths.Rules, StoreJsonContext.Files.RuleBook, logger);
        this.statistics = statistics;
        this.time = time;
        current = file.Load() ?? new RuleBook();
    }

    public event EventHandler? Changed;

    public RuleBook Current => current;

    public SpamRule? Find(int number) => current.Rules.FirstOrDefault(rule => rule.Number == number);

    /// <summary>Adds a rule under the next free number and returns that number.</summary>
    public int Add(SpamRule rule)
    {
        EnsureComplete(rule);
        var number = 0;
        Update(book =>
        {
            var highest = book.Rules.Select(existing => existing.Number).DefaultIfEmpty().Max();
            number = Math.Max(book.LastNumber, highest) + 1;
            var now = time.GetLocalNow();
            var added = rule with { Number = number, CreatedAt = now, ModifiedAt = now, ActiveSince = now };
            return book with { LastNumber = number, Rules = [.. book.Rules, added] };
        });
        return number;
    }

    /// <summary>Saves an edited rule. Its statistics are cleared when the conditions have changed.</summary>
    public void Save(SpamRule rule)
    {
        EnsureComplete(rule);
        var isRedefined = false;
        Update(book => book with
        {
            Rules = [.. book.Rules.Select(existing =>
            {
                if (existing.Number != rule.Number)
                {
                    return existing;
                }

                isRedefined = !existing.HasSameDefinition(rule);
                var now = time.GetLocalNow();
                return rule with
                {
                    CreatedAt = existing.CreatedAt,
                    ModifiedAt = isRedefined ? now : existing.ModifiedAt,
                    ActiveSince = isRedefined || (rule.IsEnabled && !existing.IsEnabled) ? now : existing.ActiveSince,
                };
            })],
        });

        if (isRedefined)
        {
            statistics.Remove([rule.Number]);
        }
    }

    public void Delete(IReadOnlyCollection<int> numbers)
    {
        Update(book => book with { Rules = [.. book.Rules.Where(rule => !numbers.Contains(rule.Number))] });
        statistics.Remove(numbers);
    }

    /// <summary>
    /// Finds enabled rules without a single match in the whole statistics period. Rules created, changed or
    /// enabled during that period are left out, because they have not had enough time to prove useful.
    /// </summary>
    public IReadOnlyList<SpamRule> FindUnused()
    {
        var limit = time.GetLocalNow().AddDays(-StatisticsStore.RetentionDays);
        return [.. current.Rules.Where(rule =>
            rule.IsEnabled
            && rule.ActiveSince <= limit
            && statistics.Count(rule.Number, StatisticsStore.RetentionDays) == 0)];
    }

    public void AddTrustedSender(string sender)
    {
        var entry = TrustedSender.Parse(sender) ?? throw new ArgumentException("Not an address or a domain.", nameof(sender));
        Update(book => book.TrustedSenders.Contains(entry, StringComparer.OrdinalIgnoreCase)
            ? book
            : book with { TrustedSenders = [.. book.TrustedSenders.Append(entry).Order(StringComparer.OrdinalIgnoreCase)] });
    }

    public void RemoveTrustedSender(string sender) =>
        Update(book => book with { TrustedSenders = [.. book.TrustedSenders.Where(entry => entry != sender)] });

    private static void EnsureComplete(SpamRule rule)
    {
        if (rule.Conditions.Count == 0 || rule.Conditions.Any(condition => !condition.IsComplete))
        {
            throw new ArgumentException("A rule needs at least one condition and all its conditions must have a value.", nameof(rule));
        }
    }

    private void Update(Func<RuleBook, RuleBook> change)
    {
        lock (gate)
        {
            var updated = change(current);
            if (updated == current)
            {
                return;
            }

            file.Save(updated);
            current = updated;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }
}
