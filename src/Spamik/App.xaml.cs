using System.IO;
using System.Windows;
using System.Windows.Markup;
using DevExpress.Utils.Localization;
using DevExpress.Xpf.Core;
using Spamik.Core.Model;
using Spamik.Resources;
using Spamik.Services;
using Spamik.Shared.Services;
using Spamik.Shared.ViewModels;
using Spamik.Views;

namespace Spamik;

/// <summary>Connects the common part of the application with WPF.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Disposed in OnExit.")]
internal sealed partial class App : System.Windows.Application, IUserInterface
{
    private TrayApplication? application;
    private AppServices? services;
    private MainWindow? window;

    static App()
    {
        // The theme must be selected before the first control is created. The one from the settings is not known yet.
        CompatibilitySettings.UseLightweightThemes = true;
        Themes.Register();
        ApplicationThemeHelper.ApplicationThemeName = Themes.GetName(InterfaceTheme.Windows);
        ApplicationThemeHelper.ActiveIconSet = XpfIconSet.Fluent;

        // By default the library blocks accessibility events to work faster, and screen readers do not see new controls.
        ClearAutomationEventsHelper.IsEnabled = false;
    }

    public App() => Dialogs = new UserDialogs(() => window);

    /// <summary>Displayed name of the application.</summary>
    public static string ProductName => AppIdentity.Spamik.Name;

    public IDialogs Dialogs { get; }

    public void Initialize(AppServices services, Action openWindow)
    {
        this.services = services;
        DispatcherUnhandledException += (_, e) =>
        {
            e.Handled = true;
            application!.ReportError(e.Exception);
        };
        XtraLocalizer.UserResourceManager = DevExpressTexts.ResourceManager;

        // Without this WPF would use American formats of numbers and dates.
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(
                System.Globalization.CultureInfo.CurrentCulture.IetfLanguageTag)));
    }

    public void ApplyTheme(InterfaceTheme theme) => ApplicationThemeHelper.ApplicationThemeName = Themes.GetName(theme);

    public Stream OpenIcon(bool hasWarning) =>
        GetResourceStream(new Uri(hasWarning ? "Assets/SpamikWarning.ico" : "Assets/Spamik.ico", UriKind.Relative)).Stream;

    public void ShowWindow(MainViewModel main)
    {
        window ??= new MainWindow(services!.Settings, main);
        window.ShowAndActivate();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        application = new TrayApplication(AppIdentity.Spamik, this);
        if (!application.Start(e.Args))
        {
            Shutdown();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        window?.CloseForever();
        application?.Dispose();
        base.OnExit(e);
    }
}
