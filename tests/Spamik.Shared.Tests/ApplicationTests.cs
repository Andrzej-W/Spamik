using System.Globalization;
using System.Text.RegularExpressions;
using Spamik.Shared.Resources;
using Spamik.Shared.Services;

namespace Spamik.Shared.Tests;

internal sealed partial class ApplicationTests
{
    [Test]
    public void Arguments_select_the_way_of_starting()
    {
        const string DefaultFolder = @"C:\Default";
        Assert.That(StartupOptions.Parse([], DefaultFolder), Is.EqualTo(new StartupOptions(false, false, false, DefaultFolder)));
        Assert.That(StartupOptions.Parse(["--autostart"], DefaultFolder), Is.EqualTo(new StartupOptions(true, false, false, DefaultFolder)));
        Assert.That(StartupOptions.Parse(["--show", "--data", @"D:\Data"], DefaultFolder), Is.EqualTo(new StartupOptions(false, true, false, @"D:\Data")));
        Assert.That(StartupOptions.Parse(["--exit", "--data"], DefaultFolder), Is.EqualTo(new StartupOptions(false, false, true, DefaultFolder)));
    }

    /// <summary>The installers look for a running application by these names.</summary>
    [TestCase("Spamik")]
    [TestCase("SpamikB")]
    public void Every_application_has_its_own_folder_and_instance(string name)
    {
        var folder = AppIdentity.All.Single(application => application.Name == name).DefaultDataFolder;

        Assert.That(Path.GetFileName(folder), Is.EqualTo(name));
        Assert.That(SingleInstance.GetName(folder), Is.EqualTo(name));
        Assert.That(SingleInstance.GetName(folder.ToUpperInvariant()), Is.EqualTo(name));
        Assert.That(SingleInstance.GetName(folder + "2"), Does.Not.EqualTo(name));
    }

    [Test]
    public void Only_one_instance_works_with_a_folder()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"spamik-test-{Guid.NewGuid():N}");
        using var first = new SingleInstance(folder);
        using var second = new SingleInstance(folder);
        using var other = new SingleInstance(folder + "-other");

        Assert.That(first.IsFirst, Is.True);
        Assert.That(second.IsFirst, Is.False);
        Assert.That(other.IsFirst, Is.True);
    }

    [TestCase(null, "pl-PL", "pl")]
    [TestCase(null, "de-DE", "en")]
    [TestCase("en", "pl-PL", "en")]
    [TestCase("pl", "en-US", "pl")]
    [TestCase("xx", "pl-PL", "pl")]
    public void Language_follows_the_user_and_then_Windows(string? selected, string windowsLanguage, string expected) =>
        Assert.That(InterfaceLanguage.Resolve(selected, CultureInfo.GetCultureInfo(windowsLanguage)), Is.EqualTo(expected));

    [Test]
    public void Every_text_has_a_Polish_translation_with_the_same_values()
    {
        var english = ReadTexts("");
        var polish = ReadTexts("pl");

        Assert.That(polish.Keys.Order(), Is.EqualTo(english.Keys.Order()));
        using (Assert.EnterMultipleScope())
        {
            foreach (var (name, text) in english)
            {
                Assert.That(GetPlaceholders(polish[name]), Is.EqualTo(GetPlaceholders(text)), name);
            }
        }
    }

    [Test]
    public async Task Autostart_uses_a_shortcut_of_the_user()
    {
        await using var application = new TestApplication();
        var user = Path.Combine(application.Folder, "user");
        var autostart = new AutostartService(
            application.Services.Settings, AppIdentity.SpamikB, user, Path.Combine(application.Folder, "shared"));
        Assert.That(autostart.IsEnabled, Is.False);

        autostart.SetEnabled(true);
        Assert.That(autostart.IsEnabled, Is.True);
        Assert.That(File.Exists(Path.Combine(user, "SpamikB.lnk")), Is.True);

        autostart.SetEnabled(false);
        Assert.That(autostart.IsEnabled, Is.False);
        Assert.That(Directory.GetFiles(user), Is.Empty);
    }

    [Test]
    public async Task Shortcut_shared_by_all_users_is_ignored_instead_of_deleted()
    {
        await using var application = new TestApplication();
        var user = Path.Combine(application.Folder, "user");
        var shared = Directory.CreateDirectory(Path.Combine(application.Folder, "shared")).FullName;
        await File.WriteAllTextAsync(Path.Combine(shared, "Spamik.lnk"), "", TestContext.CurrentContext.CancellationToken);
        var autostart = new AutostartService(application.Services.Settings, AppIdentity.Spamik, user, shared);
        Assert.That(autostart.IsEnabled, Is.True);

        autostart.SetEnabled(false);
        Assert.That(autostart.IsEnabled, Is.False);
        Assert.That(File.Exists(Path.Combine(shared, "Spamik.lnk")), Is.True);

        autostart.SetEnabled(true);
        Assert.That(autostart.IsEnabled, Is.True);
        Assert.That(Directory.Exists(user), Is.False);
    }

    private static Dictionary<string, string> ReadTexts(string culture)
    {
        // The resource manager owns the set and uses it for all later texts, so it must not be disposed here.
        var texts = Strings.ResourceManager.GetResourceSet(
            CultureInfo.GetCultureInfo(culture), createIfNotExists: true, tryParents: false)!;
        return texts.Cast<System.Collections.DictionaryEntry>().ToDictionary(text => (string)text.Key, text => (string)text.Value!);
    }

    private static IEnumerable<string> GetPlaceholders(string text) =>
        PlaceholderPattern.Matches(text).Select(match => match.Value).Distinct().Order();

    [GeneratedRegex(@"\{\d+(:\w+)?\}")]
    private static partial Regex PlaceholderPattern { get; }
}
