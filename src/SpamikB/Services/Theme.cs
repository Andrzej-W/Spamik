using System.Drawing;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Spamik.Core.Model;
using Spamik.Shared.Services;

namespace SpamikB.Services;

/// <summary>
/// Theme selected by the user and the colors of the parts of the window that are not displayed by the page. The page
/// chooses its light or dark style sheet by itself, according to <see cref="BrowserScheme" />.
/// </summary>
internal static class Theme
{
    private static InterfaceTheme selected = InterfaceTheme.Windows;

    public static bool IsDark => selected.IsDark();

    /// <summary>
    /// The browser is told about the dark mode of Windows, because it does not notice it in the oldest versions.
    /// </summary>
    public static CoreWebView2PreferredColorScheme BrowserScheme => selected switch
    {
        InterfaceTheme.Light => CoreWebView2PreferredColorScheme.Light,
        _ when IsDark => CoreWebView2PreferredColorScheme.Dark,
        _ => CoreWebView2PreferredColorScheme.Auto,
    };

    /// <summary>The same color as the background of the page (<c>--window-color</c>).</summary>
    public static Color Background => IsDark ? Color.FromArgb(0x1D, 0x1D, 0x1D) : Color.FromArgb(0xF0, 0xF0, 0xF0);

    public static Color Text => IsDark ? Color.White : Color.Black;

    public static void Select(InterfaceTheme theme)
    {
        selected = theme;
        Refresh();
    }

    /// <summary>
    /// Changes the colors of Windows Forms controls. Must be called again after a change in Windows.
    /// <see cref="SystemColorMode.System" /> is not used, because before Windows 11 it is always light.
    /// </summary>
    public static void Refresh() => Application.SetColorMode(IsDark ? SystemColorMode.Dark : SystemColorMode.Classic);
}
