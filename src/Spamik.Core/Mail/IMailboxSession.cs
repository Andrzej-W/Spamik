using Spamik.Core.Model;

namespace Spamik.Core.Mail;

internal interface IMailboxConnector
{
    /// <exception cref="MailException">The connection or the sign-in failed.</exception>
    Task<IMailboxSession> ConnectAsync(MailAccount account, string password, CancellationToken cancellationToken);
}

/// <summary>Open connection to one mail account.</summary>
internal interface IMailboxSession : IAsyncDisposable
{
    /// <summary>
    /// Downloads headers of messages received after <paramref name="oldest"/> that are not in <paramref name="known"/>
    /// and leaves out messages that are too old or no longer exist on the server.
    /// </summary>
    Task<FolderCache> SynchronizeAsync(
        MailFolderKind kind, FolderCache known, DateTimeOffset oldest, CancellationToken cancellationToken);

    /// <summary>Deletes messages found by the last synchronization of the folder.</summary>
    Task DeleteAsync(
        MailFolderKind kind, FolderCache folder, IReadOnlyList<uint> uids, DeletionMode mode, CancellationToken cancellationToken);

    Task<FolderDirectory> GetFoldersAsync(CancellationToken cancellationToken);
}

/// <summary>Folders of an account and the ones detected as spam and trash.</summary>
internal sealed record FolderDirectory(IReadOnlyList<string> Paths, string? Spam, string? Trash);
