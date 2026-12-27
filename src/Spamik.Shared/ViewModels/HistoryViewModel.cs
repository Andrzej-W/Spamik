using DevExpress.Mvvm.CodeGenerators;
using Spamik.Core.Model;
using Spamik.Core.Security;
using Spamik.Core.Storage;
using Spamik.Shared.Resources;
using Spamik.Shared.Services;

namespace Spamik.Shared.ViewModels;

/// <summary>Messages deleted by the application.</summary>
[GenerateViewModel]
internal sealed partial class HistoryViewModel
{
    private readonly AppServices services;
    private readonly IDialogs dialogs;

    [GenerateProperty]
    private IReadOnlyList<HistoryRow> rows = [];

    public HistoryViewModel(AppServices services, IDialogs dialogs)
    {
        this.services = services;
        this.dialogs = dialogs;
        var thread = new UiThread();
        services.History.Changed += (_, _) => thread.Post(Refresh);
        services.Vault.StateChanged += (_, _) => thread.Post(Refresh);
        Refresh();
    }

    public SettingsStore Settings => services.Settings;

    private void Refresh() => Rows = services.Vault.State == VaultState.Unlocked
        ? [.. services.History.GetAll().Select(message => new HistoryRow(message))]
        : [];

    [GenerateCommand]
    private async void Clear()
    {
        if (await dialogs.ConfirmAsync(Strings.ConfirmClearHistory))
        {
            services.History.Clear();
        }
    }

    private bool CanClear() => Rows.Count > 0;
}

internal sealed class HistoryRow(DeletedMessage message)
{
    public DateTime DeletedAt => message.DeletedAt.LocalDateTime;

    public string Account => message.AccountName;

    public string Folder => Labels.Get(message.Folder);

    public string SenderName => message.SenderName;

    public string SenderAddress => message.SenderAddress;

    public string Subject => message.Subject;

    public DateTime ReceivedAt => message.ReceivedAt.LocalDateTime;

    public string RuleNumbers => Labels.Join(message.Rules);

    public int? FirstRule => message.Rules.Count > 0 ? message.Rules[0] : null;

    public string Mode => Labels.Get(message.Mode);
}
