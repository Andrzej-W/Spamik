namespace Spamik.Core.Model;

/// <summary>Content of the rules file.</summary>
internal sealed record RuleBook
{
    /// <summary>Last assigned number, kept so that deleting the newest rule does not free its number.</summary>
    public int LastNumber { get; init; }

    public IReadOnlyList<SpamRule> Rules { get; init; } = [];

    /// <summary>E-mail addresses or domains whose messages are never treated as spam.</summary>
    public IReadOnlyList<string> TrustedSenders { get; init; } = [];
}
