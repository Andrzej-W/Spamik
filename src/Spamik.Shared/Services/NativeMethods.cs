using System.Runtime.InteropServices;

namespace Spamik.Shared.Services;

/// <summary>Functions of Windows that are not available in .NET.</summary>
internal static class NativeMethods
{
    private const int CornerPreference = 33;
    private const int RoundCorner = 2;
    private const int BorderColor = 34;
    private const int NoBorder = unchecked((int)0xFFFFFFFE);

    /// <summary>
    /// Rounds the corners of a window that has no frame, and removes the border that Windows would add to it.
    /// Windows 10 does not know these attributes, and the corners stay square.
    /// </summary>
    public static void RoundCorners(nint window)
    {
        _ = DwmSetWindowAttribute(window, CornerPreference, RoundCorner, sizeof(int));
        _ = DwmSetWindowAttribute(window, BorderColor, NoBorder, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int DwmSetWindowAttribute(nint window, int attribute, in int value, int size);
}
