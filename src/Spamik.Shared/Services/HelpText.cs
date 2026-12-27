using System.Globalization;
using Markdig;
using Markdig.Extensions.Tables;
using Markdig.Syntax;

namespace Spamik.Shared.Services;

/// <summary>
/// Help texts from the Markdown files in the Help folder. Every topic has a file in each language. Bold text in them
/// is always a text of the interface, which is checked by a test.
/// </summary>
internal static class HelpText
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .DisableHtml()
        .UsePipeTables(new PipeTableOptions { InferColumnWidthsFromSeparator = true })
        .Build();

    public static IReadOnlyList<string> Topics { get; } =
        ["Messages", "Rules", "TrustedSenders", "History", "Accounts", "Settings"];

    /// <summary>Reads a topic in the language of the interface.</summary>
    public static MarkdownDocument Load(string topic)
    {
        var suffix = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == InterfaceLanguage.Polish ? ".pl" : "";
        using var stream = typeof(HelpText).Assembly.GetManifestResourceStream($"Help.{topic}{suffix}.md")
            ?? throw new ArgumentOutOfRangeException(nameof(topic), topic, null);
        using var reader = new StreamReader(stream);
        return Markdown.Parse(reader.ReadToEnd(), Pipeline);
    }

    public static string ToHtml(MarkdownDocument text) => text.ToHtml(Pipeline);
}
