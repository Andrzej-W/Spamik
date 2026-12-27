using System.Drawing;
using System.Windows.Forms;
using Spamik.Core.Model;
using Spamik.Shared.Resources;
using Spamik.Shared.Services;

namespace Spamik.Shared.Tests;

internal sealed class TrayMenuTests
{
    private const int Distance = 5;

    private static readonly Rectangle Screen = new(0, 0, 1920, 1080);
    private static readonly Size Menu = new(144, 68);

    [Test]
    public void Menu_is_on_the_right_of_the_pointer() =>
        Assert.That(TrayMenu.GetLocation(new Point(300, 200), Menu, Distance, Screen), Is.EqualTo(new Point(300, 200)));

    /// <summary>The usual place, because the icon is on the taskbar at the bottom of the screen.</summary>
    [Test]
    public void Menu_is_above_the_pointer_at_the_bottom_of_the_screen() =>
        Assert.That(
            TrayMenu.GetLocation(new Point(1600, 1056), Menu, Distance, Screen),
            Is.EqualTo(new Point(1600, 1056 - 68 - Distance)));

    [Test]
    public void Menu_is_on_the_left_of_the_pointer_at_the_right_edge_of_the_screen() =>
        Assert.That(
            TrayMenu.GetLocation(new Point(1900, 200), Menu, Distance, Screen),
            Is.EqualTo(new Point(1900 - 144 - Distance, 200)));

    [Test]
    public void Menu_stays_on_a_screen_with_negative_coordinates()
    {
        var screen = new Rectangle(-1920, -200, 1920, 1080);

        Assert.That(
            TrayMenu.GetLocation(new Point(-10, 860), Menu, Distance, screen),
            Is.EqualTo(new Point(-10 - 144 - Distance, 860 - 68 - Distance)));
        Assert.That(
            TrayMenu.GetLocation(new Point(-1900, -190), Menu, Distance, new Rectangle(-1920, -200, 100, 50)),
            Is.EqualTo(new Point(-1920, -200)));
    }

    [Test]
    [Apartment(ApartmentState.STA)]
    public void Items_perform_their_commands()
    {
        var commands = new List<string>();
        using var menu = new TrayMenu(() => false, () => commands.Add("open"), () => commands.Add("exit"));

        Assert.That(
            string.Join(", ", menu.Items.Cast<ToolStripItem>().Select(item => item.Text)),
            Is.EqualTo($"{Strings.Exit}, {Strings.Open}"));
        Assert.That(menu.Items.Cast<ToolStripItem>().Select(item => item.Image), Has.None.Null);

        foreach (ToolStripItem item in menu.Items)
        {
            item.PerformClick();
        }

        Assert.That(string.Join(", ", commands), Is.EqualTo("exit, open"));
    }

    [TestCase(InterfaceTheme.Dark, true)]
    [TestCase(InterfaceTheme.Light, false)]
    public void Selected_theme_does_not_depend_on_Windows(InterfaceTheme theme, bool isDark) =>
        Assert.That(theme.IsDark(), Is.EqualTo(isDark));

    /// <summary>Windows Forms reads the same setting, but only in Windows 11.</summary>
    [Test]
    public void Theme_of_Windows_is_the_same_as_in_Windows_Forms()
    {
        Assume.That(OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000));

        Assert.That(InterfaceTheme.Windows.IsDark(), Is.EqualTo(Application.SystemColorMode == SystemColorMode.Dark));
    }
}
