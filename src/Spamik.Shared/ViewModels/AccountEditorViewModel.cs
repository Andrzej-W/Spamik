using DevExpress.Mvvm.CodeGenerators;
using Spamik.Core.Mail;
using Spamik.Core.Model;
using Spamik.Core.Processing;
using Spamik.Core.Security;
using Spamik.Shared.Resources;
using Spamik.Shared.Services;

namespace Spamik.Shared.ViewModels;

/// <summary>Form with the data of one mail account.</summary>
[GenerateViewModel]
internal sealed partial class AccountEditorViewModel
{
    private readonly MailAccount original;
    private readonly KeyVault vault;
    private readonly IMailboxConnector connector;
    private readonly IDialogs dialogs;

    [GenerateProperty]
    private MailProvider provider;

    [GenerateProperty]
    private string? name;

    [GenerateProperty]
    private string? userName;

    /// <summary>New password. It stays empty when the user does not change the stored one.</summary>
    [GenerateProperty]
    private string? password;

    [GenerateProperty]
    private string? host;

    [GenerateProperty]
    private int port;

    [GenerateProperty]
    private ConnectionSecurity security;

    [GenerateProperty]
    private bool isActive;

    [GenerateProperty]
    private bool analyzeInbox;

    [GenerateProperty]
    private string? spamFolder;

    [GenerateProperty]
    private string? trashFolder;

    /// <summary>Folders found on the server by the connection test.</summary>
    [GenerateProperty]
    private IReadOnlyList<string> folders = [];

    [GenerateProperty]
    private string message = "";

    [GenerateProperty]
    private bool isMessageError;

    [GenerateProperty]
    private bool isBusy;

    public AccountEditorViewModel(MailAccount account, KeyVault vault, IMailboxConnector connector, IDialogs dialogs)
    {
        original = account;
        this.vault = vault;
        this.connector = connector;
        this.dialogs = dialogs;
        provider = account.Provider;
        name = account.Name;
        userName = account.UserName;
        host = account.Host;
        port = account.Port;
        security = account.Security;
        isActive = account.IsActive;
        analyzeInbox = account.AnalyzeInbox;
        spamFolder = account.SpamFolder;
        trashFolder = account.TrashFolder;
        Result = account;
    }

    public event EventHandler? Completed;

    public static IReadOnlyList<Option<MailProvider>> Providers { get; } =
    [
        new(MailProvider.Imap, Strings.ProviderImap),
        new(MailProvider.Gmail, "Gmail"),
        new(MailProvider.ICloud, "iCloud"),
    ];

    public static IReadOnlyList<Option<ConnectionSecurity>> SecurityModes { get; } = Labels.SecurityModes;

    /// <summary>Saved account with the encrypted password.</summary>
    public MailAccount Result { get; private set; }

    public string Title => original.UserName.Length == 0 ? Strings.NewAccount : Strings.EditAccount;

    public bool IsCustomServer => Provider == MailProvider.Imap;

    public bool NeedsAppPassword => MailProviders.GetAppPasswordPage(Provider) is not null;

    public string PasswordLabel => NeedsAppPassword ? Strings.AppPassword : Strings.Password;

    public string PasswordHint => original.Secret is null ? "" : Strings.PasswordUnchanged;

    public string AppPasswordNote => Provider == MailProvider.Gmail ? Strings.NoteGmailPassword : Strings.NoteICloudPassword;

    private void OnProviderChanged()
    {
        Message = "";
        PropertyChanged?.Invoke(this, new(null));
    }

    [GenerateCommand]
    private void OpenAppPasswordPage()
    {
        if (MailProviders.GetAppPasswordPage(Provider) is { } page)
        {
            dialogs.Open(page.AbsoluteUri);
        }
    }

    [GenerateCommand]
    private async void Test()
    {
        if (!Validate())
        {
            return;
        }

        IsBusy = true;
        ShowMessage(Strings.Connecting, isError: false);
        try
        {
            var directory = await Task.Run(ReadFoldersAsync);
            Folders = directory.Paths;
            var spam = SpamFolder ?? directory.Spam;
            var trash = TrashFolder ?? directory.Trash;
            ShowMessage(
                spam is null ? Labels.Format(Strings.TestWithoutFolder, Strings.SpamFolder)
                    : trash is null ? Labels.Format(Strings.TestWithoutFolder, Strings.TrashFolder)
                    : Labels.Format(Strings.TestSucceeded, spam, trash),
                spam is null || trash is null);
        }
        catch (MailException exception)
        {
            var details = exception.InnerException?.Message;
            ShowMessage(
                Labels.Get(exception.Error) + (string.IsNullOrEmpty(details) ? "" : $"{Environment.NewLine}{details}"),
                isError: true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanTest() => !IsBusy;

    private void OnIsBusyChanged() => TestCommand.RaiseCanExecuteChanged();

    [GenerateCommand]
    private void Save()
    {
        if (Validate())
        {
            Result = GetDraft();
            Completed?.Invoke(this, EventArgs.Empty);
        }
    }

    private bool CanSave() => !IsBusy;

    private async Task<FolderDirectory> ReadFoldersAsync()
    {
        var draft = GetDraft();
        var secret = vault.DecryptText(draft.Secret!, SpamChecker.GetSecretPurpose(draft.Id));
        var session = await connector.ConnectAsync(draft, secret, CancellationToken.None).ConfigureAwait(false);
        await using (session.ConfigureAwait(false))
        {
            return await session.GetFoldersAsync(CancellationToken.None).ConfigureAwait(false);
        }
    }

    private bool Validate()
    {
        var problem =
            string.IsNullOrWhiteSpace(UserName) ? Strings.UserNameRequired
            : string.IsNullOrEmpty(Password) && original.Secret is null ? Strings.PasswordRequired
            : IsCustomServer && string.IsNullOrWhiteSpace(Host) ? Strings.HostRequired
            : "";
        ShowMessage(problem, isError: true);
        return problem.Length == 0;
    }

    private MailAccount GetDraft()
    {
        var user = UserName!.Trim();
        return MailProviders.ApplyDefaults(original with
        {
            Provider = Provider,
            Name = string.IsNullOrWhiteSpace(Name) ? user : Name.Trim(),
            UserName = user,
            Host = Host?.Trim() ?? "",
            Port = Port,
            Security = Security,
            Secret = string.IsNullOrEmpty(Password)
                ? original.Secret
                : vault.EncryptText(
                    MailProviders.CleanPassword(Provider, Password), SpamChecker.GetSecretPurpose(original.Id)),
            IsActive = IsActive,
            AnalyzeInbox = AnalyzeInbox,
            SpamFolder = string.IsNullOrWhiteSpace(SpamFolder) ? null : SpamFolder,
            TrashFolder = string.IsNullOrWhiteSpace(TrashFolder) ? null : TrashFolder,
        });
    }

    private void ShowMessage(string text, bool isError)
    {
        Message = text;
        IsMessageError = isError;
    }
}
