using System.Collections.ObjectModel;
using DevExpress.Mvvm.CodeGenerators;
using Spamik.Core.Model;
using Spamik.Core.Processing;
using Spamik.Core.Security;
using Spamik.Core.Storage;
using Spamik.Shared.Resources;
using Spamik.Shared.Services;

namespace Spamik.Shared.ViewModels;

/// <summary>List of mail accounts.</summary>
[GenerateViewModel]
internal sealed partial class AccountsViewModel
{
    private readonly AppServices services;
    private readonly IDialogs dialogs;

    [GenerateProperty]
    private AccountRow? currentRow;

    /// <summary>A change of an account waits until the running check ends.</summary>
    [GenerateProperty]
    private bool isBusy;

    public AccountsViewModel(AppServices services, IDialogs dialogs)
    {
        this.services = services;
        this.dialogs = dialogs;
        var thread = new UiThread();
        services.Settings.Changed += (_, _) => thread.Post(Refresh);
        services.Checker.MessagesChanged += (_, _) => thread.Post(Refresh);
        Refresh();
    }

    public ObservableCollection<AccountRow> Rows { get; } = [];

    public bool IsEmpty => Rows.Count == 0;

    public SettingsStore Settings => services.Settings;

    private void Refresh()
    {
        var accounts = services.Settings.Current.Accounts;
        // Rows are kept, so that the table does not lose its position and the selected row.
        for (var index = 0; index < accounts.Count; index++)
        {
            if (Rows.FirstOrDefault(row => row.Id == accounts[index].Id) is not { } row)
            {
                Rows.Insert(index, new AccountRow(accounts[index].Id));
            }
            else if (Rows.IndexOf(row) != index)
            {
                Rows.Move(Rows.IndexOf(row), index);
            }
        }

        while (Rows.Count > accounts.Count)
        {
            Rows.RemoveAt(Rows.Count - 1);
        }

        if (CurrentRow is not null && !Rows.Contains(CurrentRow))
        {
            CurrentRow = null;
        }

        foreach (var (row, account) in Rows.Zip(accounts))
        {
            row.Update(account, services.Checker.GetStatus(account.Id));
        }

        PropertyChanged?.Invoke(this, new(nameof(Rows)));
        PropertyChanged?.Invoke(this, new(nameof(IsEmpty)));
    }

    [GenerateCommand]
    private async void Add()
    {
        if (!await EnsureUnlockedAsync())
        {
            return;
        }

        var editor = CreateEditor(new MailAccount());
        if (await dialogs.ShowAsync(editor))
        {
            services.Settings.Update(settings => settings with { Accounts = [.. settings.Accounts, editor.Result] });
            CurrentRow = Rows.LastOrDefault();
            services.RequestCheck();
        }
    }

    [GenerateCommand]
    private async void Edit()
    {
        var account = services.Settings.Current.Accounts.FirstOrDefault(account => account.Id == CurrentRow?.Id);
        if (account is null || !await EnsureUnlockedAsync())
        {
            return;
        }

        var editor = CreateEditor(account);
        if (!await dialogs.ShowAsync(editor))
        {
            return;
        }

        var updated = editor.Result;
        await RunAsync(() => services.Checker.RunExclusiveAsync(() =>
        {
            if (updated.Host != account.Host || updated.UserName != account.UserName)
            {
                // The downloaded messages belong to another mailbox.
                services.Mail.Delete(account.Id);
            }

            services.Settings.UpdateAccount(account.Id, _ => updated);
        }, CancellationToken.None));
        services.RequestCheck();
    }

    private bool CanEdit() => CurrentRow is not null && !IsBusy;

    [GenerateCommand]
    private async void Delete()
    {
        if (CurrentRow is { } row && await dialogs.ConfirmAsync(Labels.Format(Strings.ConfirmDeleteAccount, row.Name)))
        {
            await RunAsync(() => services.Checker.DeleteAccountAsync(row.Id, CancellationToken.None));
        }
    }

    private bool CanDelete() => CurrentRow is not null && !IsBusy;

    private void OnIsBusyChanged() => EditCommand.RaiseCanExecuteChanged();

    [GenerateCommand]
    private void MoveUp() => Move(CurrentRow!, Rows[Rows.IndexOf(CurrentRow!) - 1], isAfter: false);

    private bool CanMoveUp() => CurrentRow is not null && Rows.IndexOf(CurrentRow) > 0;

    [GenerateCommand]
    private void MoveDown() => Move(CurrentRow!, Rows[Rows.IndexOf(CurrentRow!) + 1], isAfter: true);

    private bool CanMoveDown() => CurrentRow is not null && Rows.IndexOf(CurrentRow) < Rows.Count - 1;

    /// <summary>Moves a row next to another one, or to the end of the list when there is no other row.</summary>
    public void Move(AccountRow row, AccountRow? target, bool isAfter)
    {
        services.Settings.Update(settings =>
        {
            var accounts = settings.Accounts.Where(account => account.Id != row.Id).ToList();
            var index = target is null ? accounts.Count : accounts.FindIndex(account => account.Id == target.Id);
            if (settings.Accounts.FirstOrDefault(account => account.Id == row.Id) is not { } moved || index < 0)
            {
                return settings;
            }

            accounts.Insert(target is not null && isAfter ? index + 1 : index, moved);
            return accounts.SequenceEqual(settings.Accounts) ? settings : settings with { Accounts = accounts };
        });
        CurrentRow = Rows.FirstOrDefault(other => other.Id == row.Id);
    }

    private async Task RunAsync(Func<Task> action)
    {
        IsBusy = true;
        try
        {
            await action();
        }
        finally
        {
            IsBusy = false;
        }
    }

    private AccountEditorViewModel CreateEditor(MailAccount account) =>
        new(account, services.Vault, services.Connector, dialogs);

    /// <summary>Passwords of accounts can be stored only after the user has set or entered the main password.</summary>
    private async Task<bool> EnsureUnlockedAsync() => services.Vault.State switch
    {
        VaultState.NotConfigured => await dialogs.ShowAsync(new PasswordViewModel(PasswordTask.Create, services, dialogs)),
        VaultState.Locked => await dialogs.ShowAsync(new PasswordViewModel(PasswordTask.Unlock, services, dialogs)),
        _ => true,
    };
}

/// <summary>Account in the account list.</summary>
[GenerateViewModel]
internal sealed partial class AccountRow(Guid id)
{
    [GenerateProperty]
    private string name = "";

    [GenerateProperty]
    private string userName = "";

    [GenerateProperty]
    private string server = "";

    [GenerateProperty]
    private bool isActive;

    [GenerateProperty]
    private bool analyzeInbox;

    [GenerateProperty]
    private string status = "";

    [GenerateProperty]
    private bool hasError;

    public Guid Id { get; } = id;

    public void Update(MailAccount account, AccountStatus? lastCheck)
    {
        Name = account.Name;
        UserName = account.UserName;
        Server = account.Provider switch
        {
            MailProvider.Gmail => "Gmail",
            MailProvider.ICloud => "iCloud",
            _ => account.Host,
        };
        IsActive = account.IsActive;
        AnalyzeInbox = account.AnalyzeInbox;
        HasError = account.IsActive && lastCheck?.Error is not null;
        Status = !account.IsActive ? Strings.StatusInactive
            : lastCheck is null ? Strings.StatusNotChecked
            : lastCheck.Error is { } error ? Labels.Get(error)
            : Labels.Format(Strings.StatusChecked, lastCheck.CheckedAt.LocalDateTime);
    }
}
