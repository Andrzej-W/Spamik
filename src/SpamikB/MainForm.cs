using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebView.WindowsForms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Win32;
using Spamik.Core.Model;
using Spamik.Core.Storage;
using Spamik.Shared.Services;
using Spamik.Shared.ViewModels;
using SpamikB.Components;
using SpamikB.Services;

namespace SpamikB;

/// <summary>
/// The only window of the application, filled with a page displayed by Blazor. Closing it hides the application
/// in the notification area.
/// </summary>
[System.ComponentModel.DesignerCategory("")]
internal sealed class MainForm : Form
{
    /// <summary>Commands left in the context menu of a text box. All others belong to a web browser.</summary>
    private static readonly HashSet<string> EditCommands = ["undo", "redo", "cut", "copy", "paste", "selectAll"];

    private static readonly Size DefaultWindowSize = new(1280, 820);
    private static readonly Size MinimumWindowSize = new(800, 560);

    private readonly MainViewModel main;
    private readonly SettingsStore settings;
    private readonly BlazorWebView page;
    private Process? browser;

    public MainForm(IServiceProvider provider, MainViewModel main, AppServices services, Stream icon)
    {
        this.main = main;
        settings = services.Settings;
        Text = services.Identity.Name;
        Icon = new Icon(icon);
        AutoScaleMode = AutoScaleMode.None;
        page = new BlazorWebView
        {
            Dock = DockStyle.Fill,
            HostPage = Path.Combine("wwwroot", "index.html"),
            Services = provider,
        };
        page.WebView.CreationProperties = new CoreWebView2CreationProperties { IsInPrivateModeEnabled = true };
        page.BlazorWebViewInitializing += (_, e) =>
        {
            e.UserDataFolder = Path.Combine(services.Paths.Root, "WebView2");
            e.EnvironmentOptions = new CoreWebView2EnvironmentOptions
            {
                Language = System.Globalization.CultureInfo.CurrentUICulture.Name,

                // Reports about crashes could contain data of messages, so they are not sent to Microsoft.
                IsCustomCrashReportingEnabled = true,
            };
        };
        page.BlazorWebViewInitialized += (_, e) => ConfigureBrowser(e.WebView.CoreWebView2);
        page.WebView.KeyDown += OnPageKeyDown;
        page.RootComponents.Add<App>("#app");
        page.RootComponents.Add<HeadOutlet>("head::after");
        Controls.Add(page);

        ApplyTheme();
        RestorePlacement();
        SystemEvents.UserPreferenceChanged += OnPreferenceChanged;
    }

    /// <summary>Occurs when the browser has ended by itself. The window cannot be used any more.</summary>
    public event EventHandler? BrowserFailed;

    /// <summary>Whether the user can see the window.</summary>
    public bool IsDisplayed => Visible && WindowState != FormWindowState.Minimized;

    public void ShowAndActivate()
    {
        Show();
        if (WindowState == FormWindowState.Minimized)
        {
            WindowState = settings.Current.Window is { IsMaximized: true } ? FormWindowState.Maximized : FormWindowState.Normal;
        }

        Activate();
    }

    /// <summary>Applies the colors of the selected theme to the window and the page.</summary>
    public void ApplyTheme()
    {
        Theme.Refresh();
        BackColor = Theme.Background;
        FormCaptionBackColor = Theme.Background;
        FormCaptionTextColor = Theme.Text;
        page.WebView.DefaultBackgroundColor = Theme.Background;
        if (page.WebView.CoreWebView2 is { } core)
        {
            ApplyTheme(core);
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        SavePlacement();
        if (e.CloseReason is not (CloseReason.ApplicationExitCall or CloseReason.WindowsShutDown))
        {
            // The reason is not always the user, for example when Task Manager closes the window.
            e.Cancel = true;
            Hide();
        }
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (page.WebView.CoreWebView2 is { } core)
        {
            // The window is usually hidden for days.
            core.MemoryUsageTargetLevel = Visible
                ? CoreWebView2MemoryUsageTargetLevel.Normal
                : CoreWebView2MemoryUsageTargetLevel.Low;
        }
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        MinimumSize = LogicalToDeviceUnits(MinimumWindowSize);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            SystemEvents.UserPreferenceChanged -= OnPreferenceChanged;
            page.Dispose();
        }

        base.Dispose(disposing);
        if (disposing && browser is not null)
        {
            // The browser ends in the background. Until then its files are locked, and the uninstaller may delete them.
            browser.WaitForExit(TimeSpan.FromSeconds(5));
            browser.Dispose();
            browser = null;
        }
    }

    private void ConfigureBrowser(CoreWebView2 core)
    {
        browser = Process.GetProcessById((int)core.BrowserProcessId);
        ApplyTheme(core);
        core.Settings.AreBrowserAcceleratorKeysEnabled = false;
        core.Settings.AreDevToolsEnabled = Debugger.IsAttached;
        core.Settings.IsGeneralAutofillEnabled = false;
        core.Settings.IsPasswordAutosaveEnabled = false;
        core.Settings.IsPinchZoomEnabled = false;
        core.Settings.IsReputationCheckingRequired = false;
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.IsSwipeNavigationEnabled = false;
        core.Settings.IsZoomControlEnabled = false;
        core.ContextMenuRequested += OnContextMenuRequested;
        core.ProcessFailed += OnProcessFailed;
    }

    private static void ApplyTheme(CoreWebView2 core)
    {
        // In the private mode, this changes only the menus of the browser. The page still follows Windows.
        core.Profile.PreferredColorScheme = Theme.BrowserScheme;

        // An empty value restores the setting of Windows.
        var scheme = Theme.BrowserScheme switch
        {
            CoreWebView2PreferredColorScheme.Dark => "dark",
            CoreWebView2PreferredColorScheme.Light => "light",
            _ => "",
        };
        _ = core.CallDevToolsProtocolMethodAsync(
            "Emulation.setEmulatedMedia",
            $$"""{ "features": [{ "name": "prefers-color-scheme", "value": "{{scheme}}" }] }""");
    }

    /// <summary>Leaves only the commands that are useful in a text box.</summary>
    private static void OnContextMenuRequested(object? sender, CoreWebView2ContextMenuRequestedEventArgs e)
    {
        for (var index = e.MenuItems.Count - 1; index >= 0; index--)
        {
            if (!EditCommands.Contains(e.MenuItems[index].Name))
            {
                e.MenuItems.RemoveAt(index);
            }
        }

        e.Handled = e.MenuItems.Count == 0 || !e.ContextMenuTarget.IsEditable;
    }

    private void OnProcessFailed(object? sender, CoreWebView2ProcessFailedEventArgs e)
    {
        // The browser starts its other processes again by itself.
        if (e.ProcessFailedKind is CoreWebView2ProcessFailedKind.BrowserProcessExited
            or CoreWebView2ProcessFailedKind.RenderProcessExited)
        {
            BeginInvoke(() => BrowserFailed?.Invoke(this, EventArgs.Empty));
        }
    }

    private void OnPageKeyDown(object? sender, KeyEventArgs e)
    {
        var command = e.KeyData switch
        {
            Keys.F1 => main.ShowHelpCommand,
            Keys.F5 => main.CheckNowCommand,
            _ => null,
        };
        if (command?.CanExecute(null) == true)
        {
            e.Handled = true;
            command.Execute(null);
        }
    }

    private void OnPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category == UserPreferenceCategory.General)
        {
            ApplyTheme();
        }
    }

    private void RestorePlacement()
    {
        var placement = settings.Current.Window;

        // The monitor on which the window was displayed may no longer be connected.
        if (placement is not null && IsTitleBarVisible(placement))
        {
            StartPosition = FormStartPosition.Manual;
            Location = new Point((int)placement.Left, (int)placement.Top);
        }
        else
        {
            StartPosition = FormStartPosition.CenterScreen;
        }

        // Creates the window on the right monitor, whose scale is needed to calculate the size.
        _ = Handle;
        MinimumSize = LogicalToDeviceUnits(MinimumWindowSize);
        Size = LogicalToDeviceUnits(
            placement is null ? DefaultWindowSize : new Size((int)placement.Width, (int)placement.Height));
        if (placement is { IsMaximized: true })
        {
            WindowState = FormWindowState.Maximized;
        }
    }

    private static bool IsTitleBarVisible(WindowPlacement placement)
    {
        var titleBar = new Rectangle((int)(placement.Left + (placement.Width / 2)) - 50, (int)placement.Top, 100, 30);
        return Screen.AllScreens.Any(screen => screen.WorkingArea.Contains(titleBar));
    }

    /// <summary>
    /// Saves the size in device-independent units. The position is saved in pixels, because monitors with different
    /// scales have only these coordinates in common.
    /// </summary>
    private void SavePlacement()
    {
        var bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        var scale = DeviceDpi / 96.0;
        var placement = new WindowPlacement(
            bounds.Left,
            bounds.Top,
            Math.Round(bounds.Width / scale),
            Math.Round(bounds.Height / scale),
            WindowState == FormWindowState.Maximized);
        if (placement != settings.Current.Window)
        {
            settings.Update(current => current with { Window = placement });
        }
    }
}
