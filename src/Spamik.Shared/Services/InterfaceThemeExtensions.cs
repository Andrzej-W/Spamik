using System.Windows.Forms;
using Microsoft.Win32;
using Spamik.Core.Model;

namespace Spamik.Shared.Services;

internal static class InterfaceThemeExtensions
{
    private const string PersonalizationKey =
        @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    /// <summary>
    /// Whether applications should be dark in Windows. <see cref="Application.SystemColorMode" /> cannot be used,
    /// because before Windows 11 it is always light. The value does not exist until the user changes the setting.
    /// </summary>
    private static bool IsWindowsDark =>
        !SystemInformation.HighContrast && Registry.GetValue(PersonalizationKey, "AppsUseLightTheme", null) is 0;

    /// <summary>Returns whether the theme is dark now. The result may change together with the settings of Windows.</summary>
    public static bool IsDark(this InterfaceTheme theme) => theme switch
    {
        InterfaceTheme.Dark => true,
        InterfaceTheme.Light => false,
        _ => IsWindowsDark,
    };
}
