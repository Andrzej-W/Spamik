using Spamik.Core.Model;

namespace Spamik.Core.Rules;

internal static class RuleMatcher
{
    /// <summary>Returns numbers of enabled rules that classify the message as spam, in ascending order.</summary>
    public static IReadOnlyList<int> FindMatches(RuleBook book, MailHeader message) =>
        IsTrusted(book, message)
            ? []
            : [.. book.Rules.Where(rule => rule.IsEnabled && IsMatch(rule, message)).Select(rule => rule.Number).Order()];

    /// <summary>Checks the conditions only, without looking at the enabled state or trusted senders.</summary>
    public static bool IsMatch(SpamRule rule, MailHeader message)
    {
        // An empty list would satisfy "all conditions" and classify every message as spam.
        if (rule.Conditions.Count == 0 || rule.Conditions.Any(condition => !condition.IsComplete))
        {
            return false;
        }

        return rule.Mode == MatchMode.All
            ? rule.Conditions.All(condition => IsMatch(condition, message))
            : rule.Conditions.Any(condition => IsMatch(condition, message));
    }

    public static bool IsTrusted(RuleBook book, MailHeader message) =>
        book.TrustedSenders.Count > 0
        && message.SenderAddress
            .Split(MailAddressSeparator.Text, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(address => book.TrustedSenders.Any(trusted => TrustedSender.IsMatch(trusted, address)));

    private static bool IsMatch(RuleCondition condition, MailHeader message)
    {
        var actual = TextNormalizer.Normalize(message.GetField(condition.Field));
        var expected = TextNormalizer.Normalize(condition.Value);
        return condition.Operator switch
        {
            MatchOperator.Exact => actual.Equals(expected, StringComparison.OrdinalIgnoreCase),
            MatchOperator.StartsWith => actual.StartsWith(expected, StringComparison.OrdinalIgnoreCase),
            MatchOperator.EndsWith => actual.EndsWith(expected, StringComparison.OrdinalIgnoreCase),
            MatchOperator.Contains => actual.Contains(expected, StringComparison.OrdinalIgnoreCase),
            _ => throw new ArgumentOutOfRangeException(nameof(condition), condition.Operator, null),
        };
    }
}

/// <summary>Text placed between names or addresses when a header contains more than one.</summary>
internal static class MailAddressSeparator
{
    public const string Text = "; ";
}
