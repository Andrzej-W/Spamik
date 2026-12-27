using Spamik.Core.Model;

namespace Spamik.Core.Tests;

internal sealed class StorageTests : IDisposable
{
    private readonly TestEnvironment environment = new();

    private string SettingsFile => environment.Paths.Settings;

    [Test]
    public void Save_keeps_the_previous_version_as_a_backup()
    {
        SetInterval(10);
        SetInterval(15);

        Assert.That(File.ReadAllText(SettingsFile), Contains.Substring("\"checkIntervalMinutes\": 15").Using(StringComparison.Ordinal));
        Assert.That(
            File.ReadAllText($"{SettingsFile}.bak"),
            Contains.Substring("\"checkIntervalMinutes\": 10").Using(StringComparison.Ordinal));
        Assert.That(File.Exists($"{SettingsFile}.new"), Is.False);
    }

    [Test]
    public void Power_failure_between_the_renames_does_not_lose_the_new_version()
    {
        SetInterval(10);
        SetInterval(15);
        File.Move(SettingsFile, $"{SettingsFile}.new");

        using var reopened = environment.Reopen();

        Assert.That(reopened.Settings.Current.CheckIntervalMinutes, Is.EqualTo(15));
    }

    [Test]
    public void Power_failure_during_writing_leaves_the_current_version()
    {
        SetInterval(10);
        File.WriteAllText($"{SettingsFile}.new", "{ \"checkInterval");

        using var reopened = environment.Reopen();

        Assert.That(reopened.Settings.Current.CheckIntervalMinutes, Is.EqualTo(10));
        reopened.Settings.Update(settings => settings with { CheckIntervalMinutes = 1 });
        Assert.That(File.ReadAllText(SettingsFile), Contains.Substring("\"checkIntervalMinutes\": 1,").Using(StringComparison.Ordinal));
    }

    [TestCase("")]
    [TestCase("{ \"checkIntervalMinutes\": 1")]
    [TestCase("\0\0\0\0\0\0\0\0")]
    public void Damaged_file_is_replaced_with_the_backup_and_kept_for_analysis(string content)
    {
        SetInterval(10);
        SetInterval(15);
        File.WriteAllText(SettingsFile, content);

        using var reopened = environment.Reopen();

        Assert.That(reopened.Settings.Current.CheckIntervalMinutes, Is.EqualTo(10));
        Assert.That(File.ReadAllText($"{SettingsFile}.damaged"), Is.EqualTo(content));
    }

    [Test]
    public void Values_out_of_range_are_replaced_with_defaults()
    {
        File.WriteAllText(SettingsFile, """{ "checkIntervalMinutes": 4, "messageAgeDays": 31 }""");

        using var reopened = environment.Reopen();

        Assert.That(reopened.Settings.Current.CheckIntervalMinutes, Is.EqualTo(5));
        Assert.That(reopened.Settings.Current.MessageAgeDays, Is.EqualTo(7));
    }

    [Test]
    public void First_start_uses_safe_defaults()
    {
        var settings = environment.Settings.Current;

        Assert.That(settings.DeleteSpam, Is.False);
        Assert.That(settings.DeletionMode, Is.EqualTo(DeletionMode.Trash));
        Assert.That(settings.CheckIntervalMinutes, Is.EqualTo(5));
        Assert.That(settings.MessageAgeDays, Is.EqualTo(7));
        Assert.That(settings.Language, Is.Null);
        Assert.That(settings.Theme, Is.EqualTo(InterfaceTheme.Windows));
    }

    [Test]
    public void File_from_a_version_without_themes_follows_Windows()
    {
        File.WriteAllText(SettingsFile, """{ "language": "pl", "checkIntervalMinutes": 10 }""");

        using var reopened = environment.Reopen();

        Assert.That(reopened.Settings.Current.Theme, Is.EqualTo(InterfaceTheme.Windows));
        Assert.That(reopened.Settings.Current.CheckIntervalMinutes, Is.EqualTo(10));
    }

    [TestCase(InterfaceTheme.Dark, "Dark")]
    [TestCase(InterfaceTheme.Light, "Light")]
    public void Selected_theme_is_saved_by_name(InterfaceTheme theme, string name)
    {
        environment.Settings.Update(settings => settings with { Theme = theme });

        using var reopened = environment.Reopen();

        Assert.That(reopened.Settings.Current.Theme, Is.EqualTo(theme));
        Assert.That(File.ReadAllText(SettingsFile), Contains.Substring($"\"theme\": \"{name}\"").Using(StringComparison.Ordinal));
    }

    [Test]
    public void Placement_of_the_help_window_is_saved_separately()
    {
        var help = new WindowPlacement(10, 20, 600, 500, IsMaximized: false);
        Assert.That(environment.Settings.Current.HelpWindow, Is.Null);

        environment.Settings.Update(settings => settings with { HelpWindow = help });

        using var reopened = environment.Reopen();
        Assert.That(reopened.Settings.Current.HelpWindow, Is.EqualTo(help));
        Assert.That(reopened.Settings.Current.Window, Is.Null);
    }

    [Test]
    public void Placement_of_the_window_with_matches_is_saved_separately()
    {
        var matches = new WindowPlacement(30, 40, 960, 480, IsMaximized: true);
        Assert.That(environment.Settings.Current.MatchesWindow, Is.Null);

        environment.Settings.Update(settings => settings with { MatchesWindow = matches });

        using var reopened = environment.Reopen();
        Assert.That(reopened.Settings.Current.MatchesWindow, Is.EqualTo(matches));
        Assert.That(reopened.Settings.Current.HelpWindow, Is.Null);
    }

    [Test]
    public void Width_of_the_navigation_pane_is_saved()
    {
        Assert.That(environment.Settings.Current.NavigationWidth, Is.Null);

        environment.Settings.Update(settings => settings with { NavigationWidth = 312.5 });

        using var reopened = environment.Reopen();
        Assert.That(reopened.Settings.Current.NavigationWidth, Is.EqualTo(312.5));
    }

    [TestCase("219")]
    [TestCase("-1")]
    [TestCase("null")]
    public void Too_narrow_navigation_pane_gets_the_default_width(string width)
    {
        File.WriteAllText(SettingsFile, $$"""{ "navigationWidth": {{width}} }""");

        using var reopened = environment.Reopen();

        Assert.That(reopened.Settings.Current.NavigationWidth, Is.Null);
    }

    public void Dispose() => environment.Dispose();

    private void SetInterval(int minutes) =>
        environment.Settings.Update(settings => settings with { CheckIntervalMinutes = minutes });
}
