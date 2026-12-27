using System.Collections;
using System.Globalization;
using DevExpress.Blazor.Localization;
using SpamikB.Resources;
using SpamikB.Services;

namespace SpamikB.Tests;

internal sealed class ResourcesTests
{
    private const string Prefix = nameof(DxBlazorStringId) + ".";

    /// <summary>A text with an unknown name would silently stay in English after an update of the library.</summary>
    [Test]
    public void Every_Polish_text_belongs_to_the_DevExpress_library()
    {
        var names = ReadPolishTexts().Keys;

        Assert.That(names, Is.Not.Empty);
        Assert.That(names, Has.All.StartsWith(Prefix));
        Assert.That(names.Select(name => name[Prefix.Length..]).Except(Enum.GetNames<DxBlazorStringId>()), Is.Empty);
    }

    [Test]
    public void Polish_texts_are_not_empty() =>
        Assert.That(ReadPolishTexts().Where(text => string.IsNullOrWhiteSpace(text.Value)), Is.Empty);

    [TestCase(false)]
    [TestCase(true)]
    public void Icon_of_the_notification_area_has_all_sizes(bool hasWarning)
    {
        using var userInterface = new BlazorInterface();
        using var stream = userInterface.OpenIcon(hasWarning);

        foreach (var size in new[] { 16, 20, 24, 32 })
        {
            stream.Position = 0;
            using var icon = new Icon(stream, size, size);
            Assert.That(icon.Width, Is.EqualTo(size));
        }
    }

    private static Dictionary<string, string> ReadPolishTexts() =>
        DevExpressTexts.ResourceManager.GetResourceSet(CultureInfo.GetCultureInfo("pl"), createIfNotExists: true, tryParents: false)!
            .Cast<DictionaryEntry>()
            .ToDictionary(text => (string)text.Key, text => (string)text.Value!);
}
