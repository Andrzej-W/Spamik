using System.Text.Json.Serialization;
using Spamik.Core.Rules;

namespace Spamik.Core.Model;

internal enum MatchMode
{
    /// <summary>Every condition must be met.</summary>
    All,

    /// <summary>At least one condition must be met.</summary>
    Any,
}

internal enum MatchOperator
{
    Exact,
    StartsWith,
    EndsWith,
    Contains,
}

internal sealed record RuleCondition(MailField Field, MatchOperator Operator, string Value)
{
    /// <summary>
    /// Leading and trailing spaces are significant, but a value made only of spaces or invisible characters is not
    /// allowed, because it would match almost every message.
    /// </summary>
    [JsonIgnore]
    public bool IsComplete => !string.IsNullOrWhiteSpace(TextNormalizer.Normalize(Value));
}

internal sealed record SpamRule
{
    /// <summary>Permanent rule number. Numbers of deleted rules are never reused.</summary>
    public int Number { get; init; }

    /// <summary>A disabled rule takes no part in the spam check.</summary>
    public bool IsEnabled { get; init; } = true;

    public MatchMode Mode { get; init; } = MatchMode.All;

    public IReadOnlyList<RuleCondition> Conditions { get; init; } = [];

    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Last change of the conditions. Such a change also clears the rule statistics.</summary>
    public DateTimeOffset ModifiedAt { get; init; }

    /// <summary>
    /// Start of the current period of activity: creation, change of the conditions or enabling.
    /// A rule may be treated as unused only when this moment is old enough.
    /// </summary>
    public DateTimeOffset ActiveSince { get; init; }

    public bool HasSameDefinition(SpamRule other) =>
        Mode == other.Mode && Conditions.SequenceEqual(other.Conditions);
}
