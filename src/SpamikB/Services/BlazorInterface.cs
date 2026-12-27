using System.Windows.Forms;
using DevExpress.Mvvm;
using DevExpress.Utils.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Spamik.Core.Model;
using Spamik.Shared.Services;
using Spamik.Shared.ViewModels;
using SpamikB.Resources;

namespace SpamikB.Services;

/// <summary>Connects the common part of the application with Blazor.</summary>
internal sealed class BlazorInterface : IUserInterface, IDisposable
{
    private readonly BlazorDialogs dialogs = new();
    private AppServices? services;
    private ServiceProvider? provider;
    private MainForm? window;

    public BlazorInterface() => dialogs.IsWindowDisplayed = () => window is { IsDisplayed: true };

    public IDialogs Dialogs => dialogs;

    public void Initialize(AppServices services, Action openWindow)
    {
        this.services = services;
        dialogs.OpenWindow = openWindow;
        XtraLocalizer.UserResourceManager = DevExpressTexts.ResourceManager;

        // Components check the state of commands when they are rendered. The other way needs WPF.
        CommandBase.DefaultUseCommandManager = false;
    }

    public void ApplyTheme(InterfaceTheme theme)
    {
        Theme.Select(theme);
        window?.ApplyTheme();
    }

    public Stream OpenIcon(bool hasWarning) =>
        typeof(BlazorInterface).Assembly.GetManifestResourceStream(hasWarning ? "SpamikBWarning.ico" : "SpamikB.ico")!;

    public void ShowWindow(MainViewModel main)
    {
        if (window is null)
        {
            if (!WebViewRuntime.IsInstalled)
            {
                if (WebViewRuntime.AskToDownload() is { } address)
                {
                    Dialogs.Open(address);
                }

                return;
            }

            provider ??= CreateProvider(main);
            using var icon = OpenIcon(hasWarning: false);
            window = new MainForm(provider, main, services!, icon);

            // The state of the application is not kept in the page, so the next window displays the same.
            window.BrowserFailed += (_, _) => CloseWindow();
        }

        window.ShowAndActivate();
    }

    public void Shutdown() => Application.Exit();

    /// <summary>Removes the window with the browser.</summary>
    public void CloseWindow()
    {
        window?.Dispose();
        window = null;
    }

    public void Dispose()
    {
        CloseWindow();
        provider?.Dispose();
    }

    private ServiceProvider CreateProvider(MainViewModel main)
    {
        var collection = new ServiceCollection();
        collection.AddWindowsFormsBlazorWebView();
        collection.AddDevExpressBlazor();
        collection.AddSingleton<ILoggerFactory>(services!.Log);
        collection.AddSingleton(main);
        collection.AddSingleton(dialogs);
        collection.AddSingleton(services.Settings);
        return collection.BuildServiceProvider();
    }
}
