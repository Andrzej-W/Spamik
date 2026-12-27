using System.Windows.Forms;
using Spamik.Core.Model;

namespace Spamik.Shared.Services;

internal static class InterfaceThemeExtensions
{
    /// <summary>Returns whether the theme is dark now. The result may change together with the settings of Windows.</summary>
    public static bool IsDark(this InterfaceTheme theme) => theme switch
    {
        InterfaceTheme.Dark => true,
        InterfaceTheme.Light => false,
        _ => Application.SystemColorMode == SystemColorMode.Dark,
    };
}
