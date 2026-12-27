using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;
using Spamik.Core.Model;
using Spamik.Core.Security;
using Spamik.Shared.Resources;
using Spamik.Shared.ViewModels;

namespace Spamik.Shared.Services;

/// <summary>
/// Starts and stops the application. Usually only the icon in the notification area is visible.
/// All methods must be called on the user interface thread.
/// </summary>
internal sealed partial class TrayApplication(AppIdentity identity, IUserInterface userInterface) : IDisposable
{
    private readonly UiThread thread = new();
    private StartupOptions options = StartupOptions.Parse([], identity.DefaultDataFolder);
    private SingleInstance? instance;

    [SuppressMessage("Usage", "CA2213:Disposable fields should be disposed", Justification = "Disposed asynchronously.")]
    private AppServices? services;

    private ILogger? logger;
    private MainViewModel? main;
    private TrayIcon? tray;
    private InterfaceTheme? theme;
    private bool isRestarting;
    private bool isShowingError;

    /// <summary>
    /// Returns <see langword="false"/> when the application should exit at once, for example because it is already running.
    /// </summary>
    public bool Start(string[] arguments)
    {
        options = StartupOptions.Parse(arguments, identity.DefaultDataFolder);
        instance = new SingleInstance(options.DataFolder);
        if (options.IsExitRequest || !instance.IsFirst)
        {
            PassRequest(instance);
            return false;
        }

        services = new AppServices(identity, options.DataFolder);
        logger = services.Log.CreateLogger<TrayApplication>();
        if (options.IsAutostart && !services.Autostart.IsEnabled)
        {
            // The shortcut is shared by all users, but this user does not want the application to start.
            return false;
        }

        InterfaceLanguage.Apply(services.Settings.Current.Language);
        userInterface.Initialize(services, ShowWindow);
        ApplyTheme();

        // The list from which the user has chosen the theme must finish its own work first.
        services.Settings.Changed += (_, _) => thread.PostLater(ApplyTheme);
        Start(services, instance);
        return true;
    }

    /// <summary>Logs and displays an error that no other code has handled.</summary>
    public async void ReportError(Exception exception)
    {
        if (logger is not null)
        {
            LogUnhandled(logger, exception);
        }

        // An error in displaying the message must not open another one.
        if (!isShowingError)
        {
            isShowingError = true;
            try
            {
                await userInterface.Dialogs.ShowErrorAsync(Labels.Format(Strings.UnexpectedError, exception.Message));
            }
            finally
            {
                isShowingError = false;
            }

            if (tray is null)
            {
                // The application has not started, so there is nothing that the user could close.
                userInterface.Shutdown();
            }
        }
    }

    /// <summary>Stops all work after the message loop has ended. The window must already be closed.</summary>
    public void Dispose()
    {
        tray?.Dispose();
        if (services is not null)
        {
            // The scheduler never waits for the interface, so blocking its thread here is safe.
            Task.Run(async () => await services.DisposeAsync().ConfigureAwait(false)).Wait(TimeSpan.FromSeconds(10));
        }

        instance?.Dispose();
        if (isRestarting)
        {
            Process.Start(
                Environment.ProcessPath!, [StartupOptions.ShowArgument, StartupOptions.DataArgument, options.DataFolder]);
        }
    }

    private void PassRequest(SingleInstance runningInstance)
    {
        if (runningInstance.IsFirst)
        {
            return;
        }

        if (options.IsExitRequest)
        {
            runningInstance.RequestExit(TimeSpan.FromSeconds(15));
        }
        else if (!options.IsAutostart)
        {
            runningInstance.RequestShow();
        }
    }

    private void Start(AppServices appServices, SingleInstance singleInstance)
    {
        var isUnlocked = appServices.Vault.TryUnlockWithWindows();
        main = new MainViewModel(appServices, userInterface.Dialogs, Restart);
        main.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(MainViewModel.Status) or nameof(MainViewModel.Warning))
            {
                UpdateTray();
            }
        };
        tray = new TrayIcon(userInterface, () => appServices.Settings.Current.Theme.IsDark(), ShowWindow, userInterface.Shutdown);
        UpdateTray();
        singleInstance.Listen(() => thread.PostLater(ShowWindow), () => thread.PostLater(userInterface.Shutdown));
        appServices.Scheduler.Start();

        if (options.ShowsWindow || !main.HasAccounts)
        {
            ShowWindow();
        }

        if (!isUnlocked && appServices.Vault.State == VaultState.Locked)
        {
            thread.PostLater(main.AskForPassword);
        }
    }

    /// <summary>Applies the theme from the settings, unless it is already in use.</summary>
    private void ApplyTheme()
    {
        var selected = services!.Settings.Current.Theme;
        if (selected != theme)
        {
            theme = selected;
            userInterface.ApplyTheme(selected);
        }
    }

    private void ShowWindow()
    {
        if (main is not null)
        {
            userInterface.ShowWindow(main);
        }
    }

    private void Restart()
    {
        isRestarting = true;
        userInterface.Shutdown();
    }

    private void UpdateTray()
    {
        var hasWarning = main!.Warning.Length > 0;
        tray!.Update($"{identity.Name}{Environment.NewLine}{(hasWarning ? main.Warning : main.Status)}", hasWarning);
    }

    [LoggerMessage(LogLevel.Error, "Unhandled exception")]
    private static partial void LogUnhandled(ILogger logger, Exception exception);
}
