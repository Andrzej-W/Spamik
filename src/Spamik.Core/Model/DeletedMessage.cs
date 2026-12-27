namespace Spamik.Core.Model;

/// <summary>Entry of the deletion history.</summary>
internal sealed record DeletedMessage
{
    public required DateTimeOffset DeletedAt { get; init; }

    public required string AccountName { get; init; }

    public required MailFolderKind Folder { get; init; }

    public required string SenderName { get; init; }

    public required string SenderAddress { get; init; }

    public required string Subject { get; init; }

    public required DateTimeOffset ReceivedAt { get; init; }

    public required IReadOnlyList<int> Rules { get; init; }

    public required DeletionMode Mode { get; init; }
}
