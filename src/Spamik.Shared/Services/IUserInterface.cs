using Spamik.Core.Model;
using Spamik.Shared.ViewModels;

namespace Spamik.Shared.Services;

/// <summary>Part of the application that depends on the library that displays its windows.</summary>
internal interface IUserInterface
{
    IDialogs Dialogs { get; }

    /// <summary>
    /// Prepares the library. Called once, when the language is already selected and before anything is displayed.
    /// </summary>
    /// <param name="services">Services of the application.</param>
    /// <param name="openWindow">Opens the main window. Does nothing until the application has started.</param>
    void Initialize(AppServices services, Action openWindow);

    /// <summary>
    /// Changes the colors of all windows, also those that are already open. Called for the first time
    /// after <see cref="Initialize" />.
    /// </summary>
    void ApplyTheme(InterfaceTheme theme);

    /// <summary>Opens the file with the icon displayed in the notification area.</summary>
    Stream OpenIcon(bool hasWarning);

    /// <summary>Opens the main window, or brings it to the front when it is already open.</summary>
    void ShowWindow(MainViewModel main);

    /// <summary>Ends the message loop.</summary>
    void Shutdown();
}
