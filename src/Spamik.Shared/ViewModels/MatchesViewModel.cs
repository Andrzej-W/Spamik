using Spamik.Core.Storage;
using Spamik.Shared.Services;

namespace Spamik.Shared.ViewModels;

/// <summary>Downloaded messages that match the edited rule.</summary>
internal sealed class MatchesViewModel(SettingsStore settings, IEnumerable<MatchRow> rows)
{
    public SettingsStore Settings { get; } = settings;

    public IReadOnlyList<MatchRow> Rows { get; } = [.. rows];
}

internal sealed class MatchRow(StoredMessage message)
{
    public string Account => message.AccountName;

    public string Folder => Labels.Get(message.Header.Folder);

    public string SenderName => message.Header.SenderName;

    public string SenderAddress => message.Header.SenderAddress;

    public string Subject => message.Header.Subject;

    public DateTime ReceivedAt => message.Header.ReceivedAt.LocalDateTime;
}
