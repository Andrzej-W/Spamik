using System.Windows.Forms;
using Spamik.Shared.Services;
using Spamik.Shared.ViewModels;

namespace SpamikB.Services;

/// <summary>
/// Dialogs displayed inside the main window. A dialog can open another one, for example the form that resets
/// the password, so all of them are kept on a list and the last one is on the top.
/// </summary>
internal sealed class BlazorDialogs : IDialogs
{
    private readonly List<Dialog> open = [];
    private bool hasFailed;

    /// <summary>Occurs when a dialog has been opened or closed.</summary>
    public event EventHandler? Changed;

    public IReadOnlyList<Dialog> Open => open;

    /// <summary>Opens the main window.</summary>
    public Action? OpenWindow { get; set; }

    /// <summary>Returns whether the user can see the main window.</summary>
    public Func<bool> IsWindowDisplayed { get; set; } = () => false;

    /// <summary>Displays an error outside the page and waits until the user closes it.</summary>
    public Action<string> ShowOutsidePage { get; set; } = message =>
        MessageBox.Show(message, AppIdentity.SpamikB.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);

    /// <summary>Whether the page in the main window works and displays dialogs.</summary>
    public bool IsPageReady { get; set; }

    public Task<bool> ConfirmAsync(string question) => ShowAsync(new Question(question));

    public Task ShowErrorAsync(string message)
    {
        if (IsPageReady && IsWindowDisplayed() && !hasFailed)
        {
            return ShowAsync(new ErrorMessage(message));
        }

        // The user should not have to open the main window to read this. The page may also be the reason of the error.
        ShowOutsidePage(message);
        return Task.CompletedTask;
    }

    public Task<bool> ShowAsync(PasswordViewModel password)
    {
        var dialog = new Dialog(password);
        password.Completed += (_, _) => Close(dialog, isAccepted: true);
        return ShowAsync(dialog);
    }

    public Task<bool> ShowAsync(AccountEditorViewModel account)
    {
        var dialog = new Dialog(account);
        account.Completed += (_, _) => Close(dialog, isAccepted: true);
        return ShowAsync(dialog);
    }

    public Task ShowAsync(MatchesViewModel matches) => ShowAsync(new Dialog(matches));

    public void Close(Dialog dialog, bool isAccepted)
    {
        if (open.Remove(dialog))
        {
            Changed?.Invoke(this, EventArgs.Empty);
            dialog.Complete(isAccepted);
        }
    }

    /// <summary>
    /// Closes a dialog that cannot be displayed, so the code that opened it does not wait for the user forever.
    /// Errors are displayed outside the page from now on, because a dialog with an error could fail in the same way.
    /// </summary>
    public void Abandon(Dialog dialog)
    {
        hasFailed = true;
        Close(dialog, isAccepted: false);
    }

    private Task<bool> ShowAsync(object content) => ShowAsync(new Dialog(content));

    private Task<bool> ShowAsync(Dialog dialog)
    {
        open.Add(dialog);
        if (!IsWindowDisplayed())
        {
            // The page displays all open dialogs as soon as it is ready.
            OpenWindow?.Invoke();
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return dialog.Result;
    }
}

/// <summary>Dialog that waits for the user.</summary>
/// <param name="content">Object that decides which component displays the dialog.</param>
internal sealed class Dialog(object content)
{
    private readonly TaskCompletionSource<bool> result = new();

    public object Content { get; } = content;

    public Task<bool> Result => result.Task;

    public void Complete(bool isAccepted) => result.TrySetResult(isAccepted);
}

/// <summary>Question that can be answered with yes or no.</summary>
internal sealed record Question(string Text);

internal sealed record ErrorMessage(string Text);
