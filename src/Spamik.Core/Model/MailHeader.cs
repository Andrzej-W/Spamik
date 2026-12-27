namespace Spamik.Core.Model;

/// <summary>Decoded headers of a single message.</summary>
internal sealed record MailHeader
{
    public required MailFolderKind Folder { get; init; }

    /// <summary>IMAP UID, valid only together with the UIDVALIDITY value of the folder.</summary>
    public required uint Uid { get; init; }

    /// <summary>
    /// Identifier used to count a message only once. It is a hash of the account, several headers and the time of
    /// receiving, because spam often has no Message-ID or reuses the same one in different messages.
    /// </summary>
    public required string Key { get; init; }

    public string MessageId { get; init; } = "";

    public string RecipientName { get; init; } = "";

    public string RecipientAddress { get; init; } = "";

    public string SenderName { get; init; } = "";

    public string SenderAddress { get; init; } = "";

    public string Subject { get; init; } = "";

    /// <summary>
    /// Time when the server received the message (IMAP INTERNALDATE). The Date header is not used, because the sender
    /// sets it and it can be false.
    /// </summary>
    public required DateTimeOffset ReceivedAt { get; init; }

    public string SpfDomain { get; init; } = "";

    public AuthenticationOutcome SpfOutcome { get; init; }

    public string DkimDomain { get; init; } = "";

    public AuthenticationOutcome DkimOutcome { get; init; }

    /// <summary>
    /// <see langword="true"/> when the automatic check has already handled the message. A failed deletion leaves
    /// the message unprocessed, so the next check tries again.
    /// </summary>
    public bool IsProcessed { get; init; }

    public string GetField(MailField field) => field switch
    {
        MailField.RecipientName => RecipientName,
        MailField.RecipientAddress => RecipientAddress,
        MailField.SenderName => SenderName,
        MailField.SenderAddress => SenderAddress,
        MailField.Subject => Subject,
        MailField.SpfDomain => SpfDomain,
        MailField.DkimDomain => DkimDomain,
        _ => throw new ArgumentOutOfRangeException(nameof(field), field, null),
    };
}
