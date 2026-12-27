using System.Collections.ObjectModel;
using DevExpress.Mvvm.CodeGenerators;
using Spamik.Core.Model;
using Spamik.Core.Rules;
using Spamik.Core.Security;
using Spamik.Core.Storage;
using Spamik.Shared.Resources;
using Spamik.Shared.Services;

namespace Spamik.Shared.ViewModels;

/// <summary>Folder that can be displayed in the message table.</summary>
internal sealed record FolderPage(Guid AccountId, MailFolderKind Folder);

/// <summary>Messages of the selected folder and the rules that match them.</summary>
[GenerateViewModel]
internal sealed partial class MessagesViewModel
{
    private readonly AppServices services;
    private readonly IDialogs dialogs;

    [GenerateProperty]
    private string title = "";

    /// <summary>Explains why messages of this folder are not checked, when that is the case.</summary>
    [GenerateProperty]
    private string note = "";

    [GenerateProperty]
    private MessageRow? currentRow;

    public MessagesViewModel(AppServices services, IDialogs dialogs)
    {
        this.services = services;
        this.dialogs = dialogs;
        Editor = new RuleEditorViewModel(services.Rules, services.Settings, dialogs, services.GetStoredMessages);

        var thread = new UiThread();
        services.Checker.MessagesChanged += (_, e) => thread.Post(() =>
        {
            if (e.AccountId == Page?.AccountId)
            {
                Refresh();
            }
        });
        services.Rules.Changed += (_, _) => thread.Post(Refresh);
        services.Settings.Changed += (_, _) => thread.Post(UpdateTexts);
        services.Vault.StateChanged += (_, _) => thread.Post(Refresh);
    }

    public SettingsStore Settings => services.Settings;

    public FolderPage? Page { get; private set; }

    public ObservableCollection<MessageRow> Rows { get; } = [];

    public RuleEditorViewModel Editor { get; }

    /// <summary>Displays a folder. Returns <see langword="false"/> when the user wants to finish the edited rule first.</summary>
    public async Task<bool> OpenAsync(FolderPage page)
    {
        if (page == Page)
        {
            return true;
        }

        if (!await Editor.ConfirmDiscardAsync())
        {
            return false;
        }

        Page = page;
        CurrentRow = null;
        Rows.Clear();
        Refresh();
        return true;
    }

    /// <summary>Forgets the displayed folder, for example because its account has been deleted.</summary>
    public void Close()
    {
        Page = null;
        CurrentRow = null;
        Rows.Clear();
        PropertyChanged?.Invoke(this, new(nameof(Rows)));
        Editor.ShowMessage(null, []);
    }

    private void OnCurrentRowChanged()
    {
        // During a refresh the table can move the focus by itself. The edited rule must survive that.
        if (!Editor.HasChanges)
        {
            Editor.ShowMessage(CurrentRow?.Header, CurrentRow?.Rules ?? []);
        }
    }

    private void Refresh()
    {
        UpdateTexts();
        if (Page is null)
        {
            return;
        }

        var messages = services.Vault.State == VaultState.Unlocked
            ? services.Mail.Get(Page.AccountId)[Page.Folder].Messages
            : [];
        var current = messages.ToDictionary(message => message.Uid);
        foreach (var row in Rows.ToList())
        {
            // The message for which the user is defining a rule stays visible until the user finishes.
            var isEdited = Editor.HasChanges && row == CurrentRow;
            if (!current.Remove(row.Header.Uid, out var message) ? !isEdited : message.Key != row.Header.Key)
            {
                Rows.Remove(row);
            }
        }

        foreach (var message in messages.Where(message => current.ContainsKey(message.Uid)))
        {
            Rows.Add(new MessageRow(message));
        }

        var book = services.Rules.Current;
        foreach (var row in Rows)
        {
            row.Rules = RuleMatcher.FindMatches(book, row.Header);
        }

        if (!Editor.HasChanges)
        {
            Editor.ShowMessage(CurrentRow?.Header, CurrentRow?.Rules ?? []);
        }

        PropertyChanged?.Invoke(this, new(nameof(Rows)));
    }

    private void UpdateTexts()
    {
        var account = Settings.Current.Accounts.FirstOrDefault(account => account.Id == Page?.AccountId);
        if (Page is null || account is null)
        {
            Title = Note = "";
            return;
        }

        Title = $"{account.Name} – {Labels.Get(Page.Folder)}";
        Note = !account.IsActive ? Strings.NoteAccountInactive
            : !account.IsAnalyzed(Page.Folder) ? Strings.NoteFolderNotAnalyzed
            : "";
    }

    /// <summary>Protects the sender of the selected message from all rules.</summary>
    [GenerateCommand]
    private async void TrustSender()
    {
        var address = CurrentRow!.SenderAddress.Split(MailAddressSeparator.Text)[0];
        if (await dialogs.ConfirmAsync(Labels.Format(Strings.ConfirmTrustSender, address)))
        {
            services.Rules.AddTrustedSender(address);
        }
    }

    private bool CanTrustSender() =>
        CurrentRow is not null
        && TrustedSender.Parse(CurrentRow.SenderAddress.Split(MailAddressSeparator.Text)[0]) is not null
        && !RuleMatcher.IsTrusted(services.Rules.Current, CurrentRow.Header);
}
