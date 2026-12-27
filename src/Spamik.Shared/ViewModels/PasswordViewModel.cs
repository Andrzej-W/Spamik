using DevExpress.Mvvm.CodeGenerators;
using Spamik.Core.Security;
using Spamik.Shared.Resources;
using Spamik.Shared.Services;

namespace Spamik.Shared.ViewModels;

internal enum PasswordTask
{
    /// <summary>Sets the first password.</summary>
    Create,

    /// <summary>Asks for the password when Windows cannot decrypt the key.</summary>
    Unlock,
    Change,

    /// <summary>Sets a new password when the old one is lost, which deletes encrypted data.</summary>
    Reset,
}

/// <summary>All operations on the password that protects confidential data.</summary>
[GenerateViewModel]
internal sealed partial class PasswordViewModel(PasswordTask task, AppServices services, IDialogs dialogs)
{
    [GenerateProperty]
    private string? currentPassword;

    [GenerateProperty]
    private string? newPassword;

    [GenerateProperty]
    private string? repeatedPassword;

    [GenerateProperty]
    private string error = "";

    /// <summary>Checking a password takes a moment on purpose, to make guessing it slow.</summary>
    [GenerateProperty]
    private bool isBusy;

    public event EventHandler? Completed;

    public string Title => task switch
    {
        PasswordTask.Create => Strings.PasswordCreateTitle,
        PasswordTask.Unlock => Strings.PasswordUnlockTitle,
        PasswordTask.Change => Strings.PasswordChangeTitle,
        _ => Strings.PasswordResetTitle,
    };

    public string Description => task switch
    {
        PasswordTask.Create => Strings.PasswordCreateDescription,
        PasswordTask.Unlock => Strings.PasswordUnlockDescription,
        PasswordTask.Change => Strings.PasswordChangeDescription,
        _ => Strings.PasswordResetDescription,
    };

    public string ConfirmText => task == PasswordTask.Unlock ? Strings.Unlock : Strings.SetPassword;

    public bool AsksForCurrent => task is PasswordTask.Unlock or PasswordTask.Change;

    public bool AsksForNew => task != PasswordTask.Unlock;

    public bool CanReset => task == PasswordTask.Unlock;

    [GenerateCommand]
    private async void Confirm()
    {
        Error = "";
        if (AsksForNew && Validate() is { } problem)
        {
            Error = problem;
            return;
        }

        IsBusy = true;
        try
        {
            if (await Task.Run(ExecuteAsync))
            {
                Completed?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                Error = Strings.PasswordIncorrect;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Error = Labels.Format(Strings.SaveFailed, exception.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanConfirm() => !IsBusy;

    private void OnIsBusyChanged() => ConfirmCommand.RaiseCanExecuteChanged();

    /// <summary>Replaces this window with the one that sets a new password.</summary>
    [GenerateCommand]
    private async void Reset()
    {
        if (await dialogs.ShowAsync(new PasswordViewModel(PasswordTask.Reset, services, dialogs)))
        {
            Completed?.Invoke(this, EventArgs.Empty);
        }
    }

    private string? Validate() =>
        (NewPassword?.Length ?? 0) < KeyVault.MinPasswordLength
            ? Labels.Format(Strings.PasswordTooShort, KeyVault.MinPasswordLength)
            : NewPassword != RepeatedPassword ? Strings.PasswordsDiffer : null;

    private async Task<bool> ExecuteAsync()
    {
        switch (task)
        {
            case PasswordTask.Create:
                services.Vault.Create(NewPassword!);
                return true;
            case PasswordTask.Unlock:
                return services.Vault.TryUnlock(CurrentPassword ?? "");
            case PasswordTask.Change:
                if (!services.Vault.TryUnlock(CurrentPassword ?? ""))
                {
                    return false;
                }

                services.Vault.ChangePassword(NewPassword!);
                return true;
            default:
                await services.Checker.ResetPasswordAsync(NewPassword!, CancellationToken.None).ConfigureAwait(false);

                // Shows at once that the passwords of mail servers have to be entered again.
                services.RequestCheck();
                return true;
        }
    }
}
