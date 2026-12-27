using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Spamik.Shared.Resources;
using Spamik.Shared.Services;

namespace SpamikB.Services;

/// <summary>
/// Microsoft Edge WebView2 Runtime, which displays the page in the main window. It is a part of Windows 11,
/// but an administrator can remove it.
/// </summary>
internal static class WebViewRuntime
{
    private const string DownloadAddress = "https://developer.microsoft.com/microsoft-edge/webview2/";

    public static bool IsInstalled
    {
        get
        {
            try
            {
                return !string.IsNullOrEmpty(CoreWebView2Environment.GetAvailableBrowserVersionString());
            }
            catch (WebView2RuntimeNotFoundException)
            {
                return false;
            }
        }
    }

    /// <summary>Explains why the window cannot be opened.</summary>
    /// <returns>Address that the user wants to open, or <see langword="null"/>.</returns>
    public static string? AskToDownload()
    {
        var download = new TaskDialogButton(Strings.OpenDownloadPage);
        var answer = TaskDialog.ShowDialog(new TaskDialogPage
        {
            Caption = AppIdentity.SpamikB.Name,
            Heading = Strings.WebViewMissing,
            Text = Strings.WebViewMissingHint,
            Icon = TaskDialogIcon.Warning,
            Buttons = { download, new TaskDialogButton(Strings.Close) },
            DefaultButton = download,
            AllowCancel = true,
        });
        return answer == download ? DownloadAddress : null;
    }
}
