using System.Windows;
using DevExpress.Xpf.Core;
using Spamik.Core.Model;
using Spamik.Shared.Services;
using Spamik.Shared.ViewModels;
using Spamik.Views;

namespace Spamik.Services;

/// <summary>Displays modal windows. Every method returns only after the window has been closed.</summary>
/// <param name="getMainWindow">Returns the main window, which is created only when the user opens it.</param>
internal sealed class UserDialogs(Func<Window?> getMainWindow) : IDialogs
{
    public Task<bool> ConfirmAsync(string question) =>
        Task.FromResult(Show(question, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes);

    public Task ShowErrorAsync(string message)
    {
        Show(message, MessageBoxButton.OK, MessageBoxImage.Error);
        return Task.CompletedTask;
    }

    public Task<bool> ShowAsync(PasswordViewModel password)
    {
        var window = new PasswordWindow { DataContext = password };
        password.Completed += (_, _) => window.DialogResult = true;
        return Task.FromResult(ShowModal(window));
    }

    public Task<bool> ShowAsync(AccountEditorViewModel account)
    {
        var window = new AccountEditorWindow { DataContext = account };
        account.Completed += (_, _) => window.DialogResult = true;
        return Task.FromResult(ShowModal(window));
    }

    public Task ShowAsync(MatchesViewModel matches)
    {
        ShowModal(new MatchesWindow(matches), matches.Settings.Current.MatchesWindow);
        return Task.CompletedTask;
    }

    private MessageBoxResult Show(string text, MessageBoxButton buttons, MessageBoxImage icon)
    {
        var owner = GetOwner();
        return ThemedMessageBox.Show(
            owner: owner,
            title: App.ProductName,
            text: text,
            messageBoxButtons: buttons,
            icon: icon,
            windowStartupLocation: owner is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner);
    }

    /// <param name="window">Window that has not been displayed yet.</param>
    /// <param name="placement">Saved placement, or <see langword="null"/> for the middle of the owner.</param>
    private bool ShowModal(Window window, WindowPlacement? placement = null)
    {
        window.Owner = GetOwner();
        window.ShowInTaskbar = window.Owner is null;
        window.WindowStartupLocation =
            window.Owner is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
        window.RestorePlacement(placement);
        return window.ShowDialog() == true;
    }

    /// <summary>
    /// Returns the topmost dialog, the main window, or nothing when the application is hidden. The window with help is
    /// not a dialog, and the user can close it at any time.
    /// </summary>
    private Window? GetOwner()
    {
        var owner = getMainWindow();
        if (owner is not { IsVisible: true })
        {
            owner = Application.Current.Windows.OfType<PasswordWindow>().FirstOrDefault(window => window.IsVisible);
        }

        while (owner?.OwnedWindows.OfType<ThemedWindow>()
            .FirstOrDefault(window => window is { IsVisible: true } and not HelpWindow) is { } child)
        {
            owner = child;
        }

        return owner;
    }
}
