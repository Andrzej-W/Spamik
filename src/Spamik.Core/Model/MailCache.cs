namespace Spamik.Core.Model;

/// <summary>Downloaded headers of one account.</summary>
internal sealed record MailCache
{
    public FolderCache Spam { get; init; } = new();

    public FolderCache Inbox { get; init; } = new();

    public FolderCache this[MailFolderKind kind] => kind == MailFolderKind.Spam ? Spam : Inbox;

    public MailCache With(MailFolderKind kind, FolderCache folder) =>
        kind == MailFolderKind.Spam ? this with { Spam = folder } : this with { Inbox = folder };
}

internal sealed record FolderCache
{
    public string Path { get; init; } = "";

    public uint UidValidity { get; init; }

    public IReadOnlyList<MailHeader> Messages { get; init; } = [];

    /// <summary>Messages slightly older than <see cref="Oldest"/>, remembered so that they are not downloaded again.</summary>
    public IReadOnlyList<uint> SkippedUids { get; init; } = [];

    /// <summary>Age limit of the last check. Missing in files saved by versions that did not store it.</summary>
    public DateTimeOffset? Oldest { get; init; }
}
