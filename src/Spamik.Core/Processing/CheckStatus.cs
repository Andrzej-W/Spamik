using Spamik.Core.Mail;

namespace Spamik.Core.Processing;

internal enum CheckScope
{
    /// <summary>Rules are applied only to messages that have not been checked yet.</summary>
    NewMessages,

    /// <summary>Rules are applied to all downloaded messages.</summary>
    AllMessages,
}

/// <summary>Result of the last check of one account.</summary>
internal sealed record AccountStatus(DateTimeOffset CheckedAt, MailError? Error = null, string? Details = null);

internal sealed record CheckSummary(int NewMessages, int MatchedMessages, int DeletedMessages, int FailedAccounts)
{
    public static CheckSummary Empty { get; } = new(0, 0, 0, 0);

    public static CheckSummary operator +(CheckSummary left, CheckSummary right) => new(
        left.NewMessages + right.NewMessages,
        left.MatchedMessages + right.MatchedMessages,
        left.DeletedMessages + right.DeletedMessages,
        left.FailedAccounts + right.FailedAccounts);
}
