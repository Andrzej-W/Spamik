using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using Spamik.Core.Model;

namespace Spamik.Core.Mail;

internal sealed class ImapSession(ImapClient client, MailAccount account) : IMailboxSession
{
    private const int BatchSize = 250;

    // Used only when the server does not mark special folders.
    private static readonly string[] SpamNames =
    [
        "spam", "junk", "junk e-mail", "junk email", "junk mail", "bulk mail", "wiadomości-śmieci", "wiadomości śmieci",
        "śmieci", "niechciane", "wiadomości niechciane",
    ];

    private static readonly string[] TrashNames =
    [
        "trash", "kosz", "deleted items", "deleted messages", "deleted", "elementy usunięte", "usunięte", "bin",
    ];

    public Task<FolderCache> SynchronizeAsync(
        MailFolderKind kind, FolderCache known, DateTimeOffset oldest, CancellationToken cancellationToken) =>
        TranslateErrorsAsync(async () =>
        {
            var folder = await GetFolderAsync(kind, cancellationToken).ConfigureAwait(false);
            await folder.OpenAsync(FolderAccess.ReadOnly, cancellationToken).ConfigureAwait(false);

            // Message numbers are valid only as long as UIDVALIDITY of the folder does not change.
            var isSameFolder = known.Path == folder.FullName && known.UidValidity == folder.UidValidity;
            var stored = isSameFolder ? known.Messages.ToDictionary(message => message.Uid) : [];

            // After the user selects a longer period, the messages skipped before may be wanted.
            var skipped = isSameFolder && known.Oldest <= oldest ? known.SkippedUids.ToHashSet() : [];

            // The search has a precision of one day in the time zone of the server, so it needs a margin.
            var query = SearchQuery.DeliveredAfter(oldest.UtcDateTime.Date.AddDays(-1));
            var found = await folder.SearchAsync(query, cancellationToken).ConfigureAwait(false);

            var messages = found.Where(uid => stored.ContainsKey(uid.Id)).Select(uid => stored[uid.Id]).ToList();
            skipped.IntersectWith(found.Select(uid => uid.Id));
            var unknown = found.Where(uid => !stored.ContainsKey(uid.Id) && !skipped.Contains(uid.Id));
            foreach (var batch in unknown.Chunk(BatchSize))
            {
                messages.AddRange(await DownloadAsync(folder, kind, batch, cancellationToken).ConfigureAwait(false));
            }

            skipped.UnionWith(messages.Where(message => message.ReceivedAt < oldest).Select(message => message.Uid));
            return new FolderCache
            {
                Path = folder.FullName,
                UidValidity = folder.UidValidity,
                Messages = [.. messages.Where(message => message.ReceivedAt >= oldest).OrderBy(message => message.Uid)],
                SkippedUids = [.. skipped],
                Oldest = oldest,
            };
        }, cancellationToken);

    public Task DeleteAsync(
        MailFolderKind kind,
        FolderCache folder,
        IReadOnlyList<uint> uids,
        DeletionMode mode,
        CancellationToken cancellationToken) =>
        TranslateErrorsAsync(async () =>
        {
            var source = await GetFolderAsync(kind, cancellationToken).ConfigureAwait(false);

            // Find the trash first. Without it nothing may be deleted, because the user expects to be able to undo it.
            var isGmail = client.Capabilities.Contains(ImapCapability.GMailExt1);
            var trash = mode == DeletionMode.Trash || isGmail
                ? await GetTrashAsync(cancellationToken).ConfigureAwait(false)
                : null;

            var access = await source.OpenAsync(FolderAccess.ReadWrite, cancellationToken).ConfigureAwait(false);
            if (access != FolderAccess.ReadWrite || source.UidValidity != folder.UidValidity || source.FullName != folder.Path)
            {
                throw new MailException(MailError.Deletion, null);
            }

            var messages = uids.Select(uid => new UniqueId(source.UidValidity, uid)).ToList();
            if (trash is null)
            {
                await RemoveAsync(source, messages, cancellationToken).ConfigureAwait(false);
                return true;
            }

            if (!client.Capabilities.Contains(ImapCapability.Move))
            {
                await source.CopyToAsync(messages, trash, cancellationToken).ConfigureAwait(false);
                await RemoveAsync(source, messages, cancellationToken).ConfigureAwait(false);
                return true;
            }

            var moved = await source.MoveToAsync(messages, trash, cancellationToken).ConfigureAwait(false);
            if (mode == DeletionMode.Permanent && moved.Destination.Count > 0)
            {
                // Gmail only archives a message removed from the inbox. It deletes messages removed from the trash.
                await trash.OpenAsync(FolderAccess.ReadWrite, cancellationToken).ConfigureAwait(false);
                await RemoveAsync(trash, moved.Destination, cancellationToken).ConfigureAwait(false);
            }

            return true;
        }, cancellationToken);

    public Task<FolderDirectory> GetFoldersAsync(CancellationToken cancellationToken) =>
        TranslateErrorsAsync(async () =>
        {
            var folders = await ListFoldersAsync(cancellationToken).ConfigureAwait(false);
            return new FolderDirectory(
                [.. folders.Select(folder => folder.FullName).Order(StringComparer.CurrentCultureIgnoreCase)],
                Detect(folders, SpecialFolder.Junk, FolderAttributes.Junk, SpamNames)?.FullName,
                Detect(folders, SpecialFolder.Trash, FolderAttributes.Trash, TrashNames)?.FullName);
        }, cancellationToken);

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (client.IsConnected)
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                await client.DisconnectAsync(quit: true, timeout.Token).ConfigureAwait(false);
            }
        }
        catch (Exception exception) when (exception is OperationCanceledException or IOException or ProtocolException or CommandException)
        {
            // All work is done, so a server that does not say goodbye is not a problem.
        }
        finally
        {
            client.Dispose();
        }
    }

    private static async Task RemoveAsync(IMailFolder folder, IList<UniqueId> messages, CancellationToken cancellationToken)
    {
        var request = new StoreFlagsRequest(StoreAction.Add, MessageFlags.Deleted) { Silent = true };
        await folder.StoreAsync(messages, request, cancellationToken).ConfigureAwait(false);
        await folder.ExpungeAsync(messages, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<T> TranslateErrorsAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken)
    {
        try
        {
            return await action().ConfigureAwait(false);
        }
        catch (Exception exception) when (ImapConnector.TryTranslate(exception, cancellationToken) is { } translated)
        {
            throw translated;
        }
    }

    private async Task<IEnumerable<MailHeader>> DownloadAsync(
        IMailFolder folder, MailFolderKind kind, UniqueId[] uids, CancellationToken cancellationToken)
    {
        // The library uses BODY.PEEK, which does not mark messages as read.
        var request = new FetchRequest(
            MessageSummaryItems.UniqueId | MessageSummaryItems.InternalDate, HeaderParser.RequiredHeaders);
        var summaries = await folder.FetchAsync(uids, request, cancellationToken).ConfigureAwait(false);

        // A message without headers is skipped here and downloaded again during the next check.
        return summaries
            .Where(summary => summary is { Headers: not null, InternalDate: not null })
            .Select(summary => HeaderParser.Parse(
                account.Id, kind, summary.UniqueId.Id, summary.InternalDate!.Value, summary.Headers!));
    }

    private async Task<IMailFolder> GetFolderAsync(MailFolderKind kind, CancellationToken cancellationToken) =>
        kind == MailFolderKind.Inbox
            ? client.Inbox
            : await FindAsync(account.SpamFolder, SpecialFolder.Junk, FolderAttributes.Junk, SpamNames, cancellationToken).ConfigureAwait(false)
                ?? throw new MailException(MailError.SpamFolderNotFound, null);

    private async Task<IMailFolder> GetTrashAsync(CancellationToken cancellationToken) =>
        await FindAsync(account.TrashFolder, SpecialFolder.Trash, FolderAttributes.Trash, TrashNames, cancellationToken).ConfigureAwait(false)
            ?? throw new MailException(MailError.TrashFolderNotFound, null);

    private async Task<IMailFolder?> FindAsync(
        string? path,
        SpecialFolder special,
        FolderAttributes attribute,
        string[] names,
        CancellationToken cancellationToken)
    {
        if (path is null)
        {
            var folders = await ListFoldersAsync(cancellationToken).ConfigureAwait(false);
            return Detect(folders, special, attribute, names);
        }

        try
        {
            return await client.GetFolderAsync(path, cancellationToken).ConfigureAwait(false);
        }
        catch (FolderNotFoundException)
        {
            return null;
        }
    }

    private async Task<List<IMailFolder>> ListFoldersAsync(CancellationToken cancellationToken)
    {
        var folders = new List<IMailFolder>();
        foreach (var space in client.PersonalNamespaces)
        {
            folders.AddRange(await client.GetFoldersAsync(space, cancellationToken: cancellationToken).ConfigureAwait(false));
        }

        return [.. folders
            .Where(folder => (folder.Attributes & (FolderAttributes.NoSelect | FolderAttributes.NonExistent)) == 0)
            .DistinctBy(folder => folder.FullName)];
    }

    private IMailFolder? Detect(
        List<IMailFolder> folders, SpecialFolder special, FolderAttributes attribute, string[] names)
    {
        var capabilities = client.Capabilities;
        var hasSpecialFolders = capabilities.Contains(ImapCapability.SpecialUse) || capabilities.Contains(ImapCapability.XList);
        return (hasSpecialFolders ? client.GetFolder(special) : null)
            ?? folders.Find(folder => folder.Attributes.HasFlag(attribute))
            ?? names
                .Select(name => folders.Find(folder => folder.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
                .FirstOrDefault(folder => folder is not null);
    }
}
