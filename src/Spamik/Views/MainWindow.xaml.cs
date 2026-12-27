using System.ComponentModel;
using System.Windows;
using DevExpress.Xpf.Core;
using Spamik.Core.Model;
using Spamik.Core.Storage;
using Spamik.Shared.ViewModels;

namespace Spamik.Views;

/// <summary>The main window of the application. Closing it hides the application in the notification area.</summary>
internal sealed partial class MainWindow : ThemedWindow
{
    /// <summary>Width of the pages in the smallest window.</summary>
    private const double MinPageWidth = 650;

    private readonly SettingsStore settings;
    private readonly HelpViewModel help;
    private HelpWindow? helpWindow;
    private bool isClosingForever;

    public MainWindow(SettingsStore settings, MainViewModel main)
    {
        this.settings = settings;
        help = main.Help;
        DataContext = main;
        InitializeComponent();
        this.RestorePlacement(settings.Current.Window);
        NavigationColumn.MinWidth = AppSettings.MinNavigationWidth;
        if (settings.Current.NavigationWidth is { } width)
        {
            NavigationColumn.Width = new GridLength(width);
        }

        help.Requested += (_, _) => ShowHelp();
    }

    public void ShowAndActivate()
    {
        Show();
        if (WindowState == WindowState.Minimized)
        {
            WindowState = settings.Current.Window is { IsMaximized: true } ? WindowState.Maximized : WindowState.Normal;
        }

        helpWindow?.Show();
        Activate();
    }

    /// <summary>Closes the window when the application exits.</summary>
    public void CloseForever()
    {
        isClosingForever = true;
        Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        this.SavePlacement(settings, (current, placement) => current with { Window = placement });

        // The other windows are closed or hidden together with this one, but without their own events.
        foreach (var window in OwnedWindows.OfType<IPlacedWindow>())
        {
            window.SavePlacement();
        }

        if (!isClosingForever)
        {
            e.Cancel = true;
            helpWindow?.Hide();
            Hide();
        }

        base.OnClosing(e);
    }

    /// <summary>
    /// Makes the navigation pane narrower while the window has too little space for the page. The width set by the user stays in
    /// the column and comes back in a wider window. A minimum width of the other column would not do this: the grid would become
    /// wider than the window.
    /// </summary>
    private void LimitNavigationWidth(object sender, SizeChangedEventArgs e) =>
        NavigationColumn.MaxWidth = Math.Max(e.NewSize.Width - MinPageWidth, NavigationColumn.MinWidth);

    private void SaveNavigationWidth(object sender, RoutedEventArgs e) =>
        settings.Update(current => current with { NavigationWidth = NavigationColumn.Width.Value });

    private void ShowHelp()
    {
        if (helpWindow is null)
        {
            helpWindow = new HelpWindow(settings) { Owner = this, DataContext = help };
            helpWindow.Closed += (_, _) =>
            {
                helpWindow = null;
                help.IsOpen = false;
            };
        }

        helpWindow.Show();
        helpWindow.Activate();
    }
}
