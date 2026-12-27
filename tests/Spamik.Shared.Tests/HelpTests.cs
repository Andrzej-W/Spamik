using System.Globalization;
using Markdig.Extensions.Tables;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Spamik.Core.Model;
using Spamik.Shared.Resources;
using Spamik.Shared.Services;
using Spamik.Shared.ViewModels;

namespace Spamik.Shared.Tests;

internal sealed class HelpTests : IAsyncDisposable
{
    private readonly TestApplication application = new();

    [Test]
    public void Help_follows_the_page()
    {
        application.Services.Settings.Update(settings => settings with { Accounts = [new MailAccount { Name = "Home" }] });
        var main = new MainViewModel(application.Services, application.Dialogs, restart: () => { });
        Assert.That(main.Help.Text, Is.Null);

        main.ShowHelpCommand.Execute(null);

        var titles = new List<string>();
        foreach (var item in main.Items.SelectMany(item => item.Children.Prepend(item)).Where(item => item.CanSelect).ToList())
        {
            main.SelectedItem = item;
            titles.Add(GetTitle(main.Help.Text!));
        }

        var expected = HelpText.Topics.Select(topic => GetTitle(HelpText.Load(topic)));
        Assert.That(titles.Distinct(), Is.EquivalentTo(expected));
    }

    [Test]
    public void Request_is_reported_also_when_help_is_open()
    {
        var help = new HelpViewModel();
        var requests = 0;
        help.Requested += (_, _) => requests++;

        help.Open();
        help.Open();

        Assert.That(help.IsOpen, Is.True);
        Assert.That(requests, Is.EqualTo(2));
    }

    /// <summary>Protects the help texts when a text of the interface is changed.</summary>
    [Test]
    public void Bold_text_is_the_exact_text_of_the_interface(
        [ValueSource(typeof(HelpText), nameof(HelpText.Topics))] string topic, [Values("", "pl")] string language)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
        var names = Strings.ResourceManager.GetResourceSet(CultureInfo.CurrentUICulture, createIfNotExists: true, tryParents: false)!
            .Cast<System.Collections.DictionaryEntry>()
            .Select(text => (string)text.Value!);

        var bold = HelpText.Load(topic).Descendants<EmphasisInline>()
            .Where(text => text.DelimiterCount == 2)
            .Select(text => string.Concat(text.Select(part => part.ToString())))
            .Distinct();

        Assert.That(bold.Except(names), Is.Empty);
    }

    [TestCaseSource(typeof(HelpText), nameof(HelpText.Topics))]
    public void Both_languages_describe_the_same_things(string topic)
    {
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        var english = DescribeStructure(HelpText.Load(topic));

        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("pl");
        var polish = DescribeStructure(HelpText.Load(topic));

        Assert.That(polish, Is.EqualTo(english));
    }

    public ValueTask DisposeAsync() => application.DisposeAsync();

    private static string GetTitle(MarkdownDocument text) => ((HeadingBlock)text[0]).Inline!.FirstChild!.ToString()!;

    private static IEnumerable<string> DescribeStructure(MarkdownDocument text) =>
        text.Descendants<Block>().Select(block => block switch
        {
            HeadingBlock heading => $"heading {heading.Level}",
            TableCell cell => $"cell with {cell.Descendants<EmphasisInline>().Count()} names",
            _ => block.GetType().Name,
        });
}
