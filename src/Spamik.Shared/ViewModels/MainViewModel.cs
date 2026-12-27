using System.Collections.ObjectModel;
using System.Globalization;
using DevExpress.Mvvm.CodeGenerators;
using Spamik.Core.Model;
using Spamik.Core.Processing;
using Spamik.Core.Rules;
using Spamik.Core.Security;
using Spamik.Shared.Resources;
using Spamik.Shared.Services;

namespace Spamik.Shared.ViewModels;

/// <summary>Navigation, commands for all accounts and the overall state of the application.</summary>
[GenerateViewModel]
internal sealed partial class MainViewModel
{
    private readonly AppServices services;
    private readonly IDialogs dialogs;
    private readonly UiThread thread = new();
    private readonly MessagesViewModel messages;
    private readonly RulesViewModel rules;
    private readonly NavigationItem accountsItem;

    /// <summary>Numbers of spam messages with the data for which they were counted, because most changes do not affect them.</summary>
    private readonly Dictionary<FolderPage, (IReadOnlyList<MailHeader> Messages, RuleBook Rules, int Count)> spamCounts = [];

    [GenerateProperty]
    private NavigationItem? selectedItem;

    [GenerateProperty]
    private object? currentPage;

    [GenerateProperty]
    private bool isChecking;

    [GenerateProperty]
    private string status = "";

    /// <summary>What happens to spam with the current settings.</summary>
    [GenerateProperty]
    private string modeText = "";

    /// <summary>Problems that need the user's attention. Displayed also on the icon in the notification area.</summary>
    [GenerateProperty]
    private string warning = "";

    [GenerateProperty]
    private bool isLocked;

    public MainViewModel(AppServices services, IDialogs dialogs, Action restart)
    {
        this.services = services;
        this.dialogs = dialogs;
        messages = new MessagesViewModel(services, dialogs);
        rules = new RulesViewModel(services, dialogs);
        accountsItem = new NavigationItem(Strings.NavAccounts, "server", new AccountsViewModel(services, dialogs));
        Items =
        [
            new NavigationItem(Strings.NavRules, "filter_funnel", rules),
            new NavigationItem(Strings.NavTrustedSenders, "shield", new TrustedSendersViewModel(services)),
            new NavigationItem(Strings.NavHistory, "history", new HistoryViewModel(services, dialogs)),
            accountsItem,
            new NavigationItem(Strings.NavSettings, "settings_gear", new SettingsViewModel(services, dialogs, restart)),
        ];

        services.Settings.Changed += (_, _) => thread.Post(Refresh);
        services.Vault.StateChanged += (_, _) => thread.Post(Refresh);
        services.Checker.StatusChanged += (_, _) => thread.Post(Refresh);
        services.Checker.MessagesChanged += (_, _) => thread.Post(Refresh);
        services.Rules.Changed += (_, _) => thread.Post(Refresh);
        Refresh();
        SelectedItem = Items.SelectMany(item => item.Children).FirstOrDefault() ?? accountsItem;
    }

    public ObservableCollection<NavigationItem> Items { get; }

    public HelpViewModel Help { get; } = new();

    public bool HasAccounts => services.Settings.Current.Accounts.Count > 0;

    /// <summary>Asks for the password. Used at startup when Windows cannot decrypt the key.</summary>
    [GenerateCommand]
    private async void Unlock() => await dialogs.ShowAsync(new PasswordViewModel(PasswordTask.Unlock, services, dialogs));

    public void AskForPassword() => Unlock();

    private async void OnSelectedItemChanged(NavigationItem? previous)
    {
        if (SelectedItem?.Page is FolderPage page)
        {
            if (!await messages.OpenAsync(page))
            {
                // The control is still processing the change, so the selection can be restored only afterwards.
                thread.PostLater(() => SelectedItem = previous);
                return;
            }

            CurrentPage = messages;
        }
        else if (SelectedItem?.Page is { } other)
        {
            if (other == rules)
            {
                rules.Refresh();
            }

            CurrentPage = other;
        }
    }

    private void OnCurrentPageChanged() => Help.Follow(CurrentPage);

    private void OnIsCheckingChanged() => CheckNowCommand.RaiseCanExecuteChanged();

    private void Refresh()
    {
        RefreshAccounts();
        var settings = services.Settings.Current;
        IsChecking = services.Checker.IsRunning;
        IsLocked = services.Vault.State == VaultState.Locked;
        ModeText = !settings.DeleteSpam ? Strings.ModeStatistics
            : settings.DeletionMode == DeletionMode.Trash ? Strings.ModeTrash
            : Strings.ModePermanent;
        Status = GetStatus();
        Warning = IsLocked ? Strings.WarningLocked : string.Join(Environment.NewLine, GetAccountErrors());
        PropertyChanged?.Invoke(this, new(nameof(Items)));
    }

    private string GetStatus()
    {
        if (IsChecking)
        {
            return Strings.Checking;
        }

        var summary = services.Checker.LastSummary;
        return services.Checker.LastFinishedAt is { } finished
            ? Labels.Format(
                Strings.LastCheck, finished.LocalDateTime, summary.NewMessages, summary.MatchedMessages, summary.DeletedMessages)
            : HasAccounts ? Strings.NotCheckedYet : Strings.NoAccounts;
    }

    private IEnumerable<string> GetAccountErrors() => services.Settings.Current.Accounts
        .Where(account => account.IsActive)
        .Select(account => (account.Name, services.Checker.GetStatus(account.Id)?.Error))
        .Where(account => account.Error is not null)
        .Select(account => $"{account.Name}: {Labels.Get(account.Error!.Value)}");

    /// <summary>Displays every account with its folders above the other items.</summary>
    private void RefreshAccounts()
    {
        var accounts = services.Settings.Current.Accounts;
        var groups = Items.Where(item => item.Page is null).ToList();
        var expected = accounts.Select(account => new FolderPage(account.Id, MailFolderKind.Spam));
        if (!groups.Select(group => group.Children[0].Page).SequenceEqual(expected))
        {
            RebuildAccounts(accounts, groups);
            groups = [.. Items.Where(item => item.Page is null)];
        }

        foreach (var (group, account) in groups.Zip(accounts))
        {
            group.Title = account.Name;
            group.HasError = account.IsActive && services.Checker.GetStatus(account.Id)?.Error is not null;
            group.Badge = group.HasError ? "!" : null;
            var cache = services.Vault.State == VaultState.Unlocked ? services.Mail.Get(account.Id) : new MailCache();
            foreach (var item in group.Children)
            {
                var page = (FolderPage)item.Page!;
                item.Badge = GetMessageCount(page, cache[page.Folder].Messages);
            }
        }
    }

    /// <summary>
    /// Returns the number of messages. As long as spam is not deleted, the number of messages that match the rules is in front of
    /// it, for example "6/10". They are the same messages that have a rule number in the message table.
    /// </summary>
    private string? GetMessageCount(FolderPage page, IReadOnlyList<MailHeader> messages) =>
        messages.Count == 0 ? null
        : services.Settings.Current.DeleteSpam ? messages.Count.ToString(CultureInfo.CurrentCulture)
        : string.Create(CultureInfo.CurrentCulture, $"{CountSpam(page, messages)}/{messages.Count}");

    private int CountSpam(FolderPage page, IReadOnlyList<MailHeader> messages)
    {
        var book = services.Rules.Current;
        if (!spamCounts.TryGetValue(page, out var known) || known.Messages != messages || known.Rules != book)
        {
            known = (messages, book, messages.Count(message => RuleMatcher.FindMatches(book, message).Count > 0));
            spamCounts[page] = known;
        }

        return known.Count;
    }

    private void RebuildAccounts(IReadOnlyList<MailAccount> accounts, List<NavigationItem> groups)
    {
        spamCounts.Clear();
        var selectedPage = SelectedItem?.Page;
        foreach (var group in groups)
        {
            Items.Remove(group);
        }

        foreach (var (index, account) in accounts.Index())
        {
            Items.Insert(index, new NavigationItem(account.Name, "mail")
            {
                Children =
                {
                    new NavigationItem(Strings.FolderSpam, "mail", new FolderPage(account.Id, MailFolderKind.Spam)),
                    new NavigationItem(Strings.FolderInbox, "mail_inbox", new FolderPage(account.Id, MailFolderKind.Inbox)),
                },
            });
        }

        if (messages.Page is { } page && accounts.All(account => account.Id != page.AccountId))
        {
            messages.Close();
        }

        if (selectedPage is FolderPage)
        {
            SelectedItem = Items.SelectMany(item => item.Children).FirstOrDefault(item => selectedPage.Equals(item.Page))
                ?? accountsItem;
        }

        PropertyChanged?.Invoke(this, new(nameof(HasAccounts)));
    }

    /// <summary>Displays help for the current page.</summary>
    [GenerateCommand]
    private void ShowHelp() => Help.Open();

    /// <summary>Downloads new messages and applies the rules to them.</summary>
    [GenerateCommand]
    private async void CheckNow() =>
        await Task.Run(() => services.Checker.CheckAsync(CheckScope.NewMessages, CancellationToken.None));

    private bool CanCheckNow() => CanCheck();

    /// <summary>Applies the rules to all downloaded messages of all accounts.</summary>
    [GenerateCommand]
    private async void CheckAll()
    {
        var question = services.Settings.Current switch
        {
            { DeleteSpam: false } => null,
            { DeletionMode: DeletionMode.Trash } => Strings.ConfirmCheckAllTrash,
            _ => Strings.ConfirmCheckAllPermanent,
        };
        if (question is null || await dialogs.ConfirmAsync(question))
        {
            await Task.Run(() => services.Checker.CheckAsync(CheckScope.AllMessages, CancellationToken.None));
        }
    }

    private bool CanCheckAll() => CanCheck();

    private bool CanCheck() => !IsChecking && !IsLocked && services.Settings.Current.Accounts.Any(account => account.IsActive);
}
