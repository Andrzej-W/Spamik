using System.Drawing;
using System.Windows.Forms;

namespace Spamik.Shared.Services;

/// <summary>
/// Icon in the notification area of the taskbar. NotifyIconService from the DevExpress library is not used,
/// because its menu needs an active window and this application usually does not show any.
/// </summary>
internal sealed class TrayIcon : IDisposable
{
    /// <summary>Longest text accepted by Windows.</summary>
    private const int MaxTooltipLength = 127;

    private readonly Icon normalIcon;
    private readonly Icon warningIcon;
    private readonly NotifyIcon icon;
    private readonly TrayMenu menu;

    public TrayIcon(IUserInterface userInterface, Func<bool> isDark, Action open, Action exit)
    {
        normalIcon = LoadIcon(userInterface, hasWarning: false);
        warningIcon = LoadIcon(userInterface, hasWarning: true);
        menu = new TrayMenu(isDark, open, exit);
        icon = new NotifyIcon { Icon = normalIcon, ContextMenuStrip = menu, Visible = true };

        // Windows has already swapped the buttons here when the user is left-handed.
        icon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                open();
            }
        };
    }

    public void Update(string tooltip, bool hasWarning)
    {
        icon.Text = tooltip.Length <= MaxTooltipLength ? tooltip : $"{tooltip[..(MaxTooltipLength - 1)]}…";
        icon.Icon = hasWarning ? warningIcon : normalIcon;
    }

    public void Dispose()
    {
        icon.Visible = false;
        icon.Dispose();
        menu.Dispose();
        normalIcon.Dispose();
        warningIcon.Dispose();
    }

    private static Icon LoadIcon(IUserInterface userInterface, bool hasWarning)
    {
        using var stream = userInterface.OpenIcon(hasWarning);
        return new Icon(stream, SystemInformation.SmallIconSize);
    }
}
