namespace Spamik.Core.Model;

/// <summary>Result of an SPF or DKIM check, as reported by the receiving mail server.</summary>
internal enum AuthenticationOutcome
{
    /// <summary>The server did not report any result.</summary>
    Unknown,
    Pass,
    Fail,
    SoftFail,
    Neutral,

    /// <summary>The sender's domain does not publish the data needed for the check.</summary>
    None,

    /// <summary>The check could not be completed because of a temporary or permanent error.</summary>
    Error,
}
