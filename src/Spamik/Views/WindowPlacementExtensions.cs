using System.Windows;
using Spamik.Core.Model;
using Spamik.Core.Storage;

namespace Spamik.Views;

/// <summary>Dialog or another window that belongs to the main one and has its own saved placement.</summary>
internal interface IPlacedWindow
{
    void SavePlacement();
}

/// <summary>Remembers where the user has placed a window.</summary>
internal static class WindowPlacementExtensions
{
    /// <summary>Must be called before the window is displayed for the first time.</summary>
    public static void RestorePlacement(this Window window, WindowPlacement? placement)
    {
        if (placement is null)
        {
            return;
        }

        window.Width = Math.Max(placement.Width, window.MinWidth);
        window.Height = Math.Max(placement.Height, window.MinHeight);

        // The monitor on which the window was displayed may no longer be connected.
        var screens = new Rect(
            SystemParameters.VirtualScreenLeft,
            SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth,
            SystemParameters.VirtualScreenHeight);
        var titleBar = new Rect(placement.Left + (window.Width / 2) - 50, placement.Top, 100, 30);
        if (screens.Contains(titleBar))
        {
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = placement.Left;
            window.Top = placement.Top;
        }

        if (placement.IsMaximized)
        {
            window.WindowState = WindowState.Maximized;
        }
    }

    /// <summary>Does nothing when the window has not been displayed yet.</summary>
    public static void SavePlacement(
        this Window window, SettingsStore settings, Func<AppSettings, WindowPlacement, AppSettings> change)
    {
        if (window.RestoreBounds is { IsEmpty: false } bounds)
        {
            var placement = new WindowPlacement(
                bounds.Left, bounds.Top, bounds.Width, bounds.Height, window.WindowState == WindowState.Maximized);
            settings.Update(current => change(current, placement));
        }
    }
}
