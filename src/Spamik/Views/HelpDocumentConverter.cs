using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Markup;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Block = System.Windows.Documents.Block;
using Inline = System.Windows.Documents.Inline;
using Markdown = Markdig.Syntax;
using MarkdownTables = Markdig.Extensions.Tables;

namespace Spamik.Views;

/// <summary>
/// Converts a help text to a WPF document. Supports only the elements used in the help texts, and a test checks that
/// there are no others. The appearance is defined in the styles of the window.
/// </summary>
[MarkupExtensionReturnType(typeof(IValueConverter))]
internal sealed class HelpDocumentConverter : MarkupExtension, IValueConverter
{
    public override object ProvideValue(IServiceProvider serviceProvider) => this;

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is MarkdownDocument text ? CreateDocument(text) : null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();

    public static FlowDocument CreateDocument(MarkdownDocument text)
    {
        var document = new FlowDocument();
        document.Blocks.AddRange(text.Select(CreateBlock));
        return document;
    }

    private static Block CreateBlock(Markdown.Block block) => block switch
    {
        HeadingBlock heading => WithStyle(CreateParagraph(heading), $"HelpHeading{heading.Level}"),
        ParagraphBlock paragraph => CreateParagraph(paragraph),
        ListBlock list => CreateList(list),
        QuoteBlock quote => CreateSection(quote),
        MarkdownTables.Table table => CreateTable(table),
        _ => throw NotSupported(block),
    };

    private static Paragraph CreateParagraph(LeafBlock block)
    {
        var paragraph = new Paragraph();
        paragraph.Inlines.AddRange(block.Inline!.Select(CreateInline));
        return paragraph;
    }

    private static List CreateList(ListBlock block)
    {
        var list = new List { MarkerStyle = block.IsOrdered ? TextMarkerStyle.Decimal : TextMarkerStyle.Disc };
        foreach (var child in block.Cast<ListItemBlock>())
        {
            var item = new ListItem();
            item.Blocks.AddRange(child.Select(CreateBlock));
            list.ListItems.Add(item);
        }

        return list;
    }

    private static Section CreateSection(QuoteBlock block)
    {
        var section = new Section();
        section.Blocks.AddRange(block.Select(CreateBlock));
        return section;
    }

    private static Table CreateTable(MarkdownTables.Table block)
    {
        var table = new Table();
        foreach (var column in block.ColumnDefinitions.Take(block.Cast<MarkdownTables.TableRow>().First().Count))
        {
            table.Columns.Add(new TableColumn { Width = new GridLength(column.Width, GridUnitType.Star) });
        }

        var rows = new TableRowGroup();
        table.RowGroups.Add(rows);
        foreach (var child in block.Cast<MarkdownTables.TableRow>())
        {
            var row = new TableRow();
            foreach (var cell in child.Cast<MarkdownTables.TableCell>())
            {
                var content = WithStyle(new TableCell(), child.IsHeader ? "HelpHeaderCell" : "HelpCell");
                content.Blocks.AddRange(cell.Select(CreateBlock));
                row.Cells.Add(content);
            }

            rows.Rows.Add(row);
        }

        return table;
    }

    private static Inline CreateInline(Markdown.Inlines.Inline inline) => inline switch
    {
        LiteralInline literal => new Run(literal.Content.ToString()),
        CodeInline code => WithStyle(new Run(code.Content), "HelpCode"),
        LinkInline { IsImage: false, Url: { } address } link =>
            AddContent(new Hyperlink { NavigateUri = new Uri(address), ToolTip = address }, link),
        EmphasisInline { DelimiterCount: 1 } emphasis => AddContent(new Italic(), emphasis),
        EmphasisInline { DelimiterCount: 2 } emphasis => AddContent(new Bold(), emphasis),

        // Lines in the file are not lines on the screen.
        LineBreakInline { IsHard: false } => new Run(" "),
        _ => throw NotSupported(inline),
    };

    private static Span AddContent(Span span, ContainerInline container)
    {
        span.Inlines.AddRange(container.Select(CreateInline));
        return span;
    }

    private static T WithStyle<T>(T element, string style)
        where T : TextElement
    {
        element.SetResourceReference(FrameworkContentElement.StyleProperty, style);
        return element;
    }

    private static NotSupportedException NotSupported(MarkdownObject element) =>
        new($"{element.GetType().Name} in line {element.Line + 1} is not supported.");
}
