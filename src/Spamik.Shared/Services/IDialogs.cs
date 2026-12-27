using System.Diagnostics;
using Spamik.Shared.ViewModels;

namespace Spamik.Shared.Services;

/// <summary>Windows that need an answer from the user.</summary>
internal interface IDialogs
{
    Task<bool> ConfirmAsync(string question);

    Task ShowErrorAsync(string message);

    /// <summary>Returns <see langword="true"/> when the user completed the operation.</summary>
    Task<bool> ShowAsync(PasswordViewModel password);

    /// <summary>Returns <see langword="true"/> when the user saved the account.</summary>
    Task<bool> ShowAsync(AccountEditorViewModel account);

    Task ShowAsync(MatchesViewModel matches);

    /// <summary>Opens a web page or a folder in the default program.</summary>
    void Open(string address) => Process.Start(new ProcessStartInfo(address) { UseShellExecute = true })?.Dispose();
}
