namespace Spamik.Core.Model;

internal enum MailProvider
{
    /// <summary>Any IMAP server with a user name and a password.</summary>
    Imap,
    Gmail,
    ICloud,
}

internal enum ConnectionSecurity
{
    /// <summary>TLS from the start of the connection, usually on port 993.</summary>
    Tls,

    /// <summary>Upgrade to TLS after connecting, usually on port 143.</summary>
    StartTls,

    /// <summary>No encryption. Accepted only for a server on the local computer.</summary>
    None,
}

internal sealed record MailAccount
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string Name { get; init; } = "";

    public MailProvider Provider { get; init; }

    public string Host { get; init; } = "";

    public int Port { get; init; } = 993;

    public ConnectionSecurity Security { get; init; }

    public string UserName { get; init; } = "";

    /// <summary>Encrypted password.</summary>
    public string? Secret { get; init; }

    public bool IsActive { get; init; } = true;

    /// <summary>When set, rules are applied to the inbox as well as to the spam folder.</summary>
    public bool AnalyzeInbox { get; init; }

    /// <summary>Path of the spam folder, or <see langword="null"/> to detect it.</summary>
    public string? SpamFolder { get; init; }

    /// <summary>Path of the trash folder, or <see langword="null"/> to detect it.</summary>
    public string? TrashFolder { get; init; }

    public bool IsAnalyzed(MailFolderKind folder) => folder == MailFolderKind.Spam || AnalyzeInbox;
}
