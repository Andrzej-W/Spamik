using System.ComponentModel;
using System.Windows.Navigation;
using DevExpress.Xpf.Core;
using Spamik.Core.Storage;

namespace Spamik.Views;

/// <summary>Help for the current page, displayed next to the main window while the user works.</summary>
internal sealed partial class HelpWindow : ThemedWindow, IPlacedWindow
{
    private readonly SettingsStore settings;

    public HelpWindow(SettingsStore settings)
    {
        this.settings = settings;
        InitializeComponent();
        this.RestorePlacement(settings.Current.HelpWindow);
    }

    public void SavePlacement() =>
        this.SavePlacement(settings, (current, placement) => current with { HelpWindow = placement });

    protected override void OnClosing(CancelEventArgs e)
    {
        SavePlacement();
        base.OnClosing(e);
    }

    private void OnClose(object sender, System.Windows.Input.ExecutedRoutedEventArgs e) => Close();

    private void OnLinkClicked(object sender, RequestNavigateEventArgs e)
    {
        e.Handled = true;
        ((App)System.Windows.Application.Current).Dialogs.Open(e.Uri.AbsoluteUri);
    }
}
