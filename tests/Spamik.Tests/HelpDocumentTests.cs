using System.Globalization;
using System.Windows.Documents;
using Markdig.Syntax;
using Spamik.Shared.Services;
using Spamik.Views;

namespace Spamik.Tests;

[Apartment(ApartmentState.STA)]
internal sealed class HelpDocumentTests
{
    [Test]
    public void Every_help_text_can_be_displayed(
        [ValueSource(typeof(HelpText), nameof(HelpText.Topics))] string topic, [Values("en", "pl")] string language)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
        var text = HelpText.Load(topic);

        var document = HelpDocumentConverter.CreateDocument(text);

        var title = new TextRange(document.ContentStart, document.Blocks.FirstBlock.ContentEnd).Text;
        Assert.That(document.Blocks, Has.Count.EqualTo(text.Count));
        Assert.That(title, Is.Not.Empty);

        // The window has styles for these levels.
        Assert.That(text.Descendants<HeadingBlock>().Select(heading => heading.Level), Is.All.InRange(1, 3));
    }
}
