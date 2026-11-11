using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Markdig;
using Markdig.Extensions.Mathematics;
using Markdig.Extensions.Tables;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace AIFront.Core;

/// <summary>Projects bounded assistant text into portable display content and a nonexecuting plain-text fallback.</summary>
public static class AssistantContentNormalizer
{
    public const int MaximumBytes = 64 * 1024;
    static readonly MarkdownPipeline pipeline = CreateMarkdownPipeline();
    static readonly Regex leadingMarkdownLink = new(@"^\[(?:[^\]\\\r\n]|\\.)*\]\s*(?:\(|\[)", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50));
    static readonly Regex explicitDataRequest = new(@"\b(json|code|schema|literal|verbatim)\b|```", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50));

    /// <summary>Creates the reference .NET parser configuration; renderers must separately restrict links, images and generated markup.</summary>
    public static MarkdownPipeline CreateMarkdownPipeline() => new MarkdownPipelineBuilder { MaximumNestingDepth = 32 }
        .DisableHtml().UsePipeTables().UseMathematics().Build();

    /// <summary>Returns null while a possible conversational response envelope is incomplete; completed data is never discarded.</summary>
    public static ChatMessage? Normalize(string text, string userMessage, string format = "markdown", bool completed = true)
    {
        if (text is null) throw new ArgumentNullException(nameof(text));
        if (Encoding.UTF8.GetByteCount(text) > MaximumBytes)
            throw new ArgumentException("Assistant content exceeds the size limit.", nameof(text));
        var conversational = format == "markdown" && !explicitDataRequest.IsMatch(userMessage);
        var trimmed = text.Trim();
        if (format == "markdown" && leadingMarkdownLink.IsMatch(trimmed))
            return MarkdownMessage(text);
        if (trimmed.StartsWith('{') || trimmed.StartsWith('['))
        {
            if (!completed && conversational)
                return null;
            try
            {
                using var json = JsonDocument.Parse(trimmed, new JsonDocumentOptions { MaxDepth = 32 });
                if (conversational && json.RootElement.ValueKind == JsonValueKind.Object)
                {
                    var fields = json.RootElement.EnumerateObject().ToArray();
                    if (fields.Length == 1 && fields[0].NameEquals("response") && fields[0].Value.ValueKind == JsonValueKind.String)
                    {
                        text = fields[0].Value.GetString() ?? "";
                        return MarkdownMessage(text);
                    }
                }
                return PlainMessage(text);
            }
            catch (JsonException)
            {
                return PlainMessage(text);
            }
        }
        return format == "markdown" ? MarkdownMessage(text) : PlainMessage(text);
    }

    static ChatMessage PlainMessage(string text) => new("assistant", text);

    static ChatMessage MarkdownMessage(string text)
    {
        try
        {
            var output = new StringBuilder();
            foreach (var block in Markdown.Parse(text, pipeline))
                AppendBlock(block, output, text);
            var plain = output.ToString().TrimEnd('\r', '\n');
            return new("assistant", text) { Format = "markdown", PlainText = plain.Length == 0 ? text : plain };
        }
        catch (InvalidOperationException)
        {
            return PlainMessage(text);
        }
    }

    static void AppendBlock(Block block, StringBuilder output, string source)
    {
        switch (block)
        {
            case TableRow row:
                for (var index = 0; index < row.Count; index++)
                {
                    if (index > 0) output.Append(" | ");
                    var cell = new StringBuilder();
                    AppendBlock(row[index], cell, source);
                    output.Append(cell.ToString().TrimEnd('\r', '\n'));
                }
                output.AppendLine();
                break;
            case ListBlock list:
                var number = int.TryParse(list.OrderedStart, out var start) ? start : 1;
                foreach (var child in list)
                {
                    output.Append(list.IsOrdered ? $"{number++}. " : "• ");
                    AppendBlock(child, output, source);
                }
                break;
            case MathBlock math:
                output.AppendLine(math.Lines.ToString());
                break;
            case CodeBlock code:
                output.AppendLine(code.Lines.ToString());
                break;
            case LeafBlock leaf when leaf.Inline != null:
                AppendInline(leaf.Inline, output, source);
                output.AppendLine();
                break;
            case ContainerBlock container:
                foreach (var child in container) AppendBlock(child, output, source);
                break;
            default:
                AppendSource(block, output, source);
                output.AppendLine();
                break;
        }
        if (block is ParagraphBlock or HeadingBlock or CodeBlock or Table)
            output.AppendLine();
    }

    static void AppendInline(Inline inline, StringBuilder output, string source)
    {
        switch (inline)
        {
            case LiteralInline literal: output.Append(literal.Content); break;
            case CodeInline code: output.Append(code.Content); break;
            case HtmlEntityInline entity: output.Append(entity.Transcoded); break;
            case LineBreakInline: output.AppendLine(); break;
            case AutolinkInline link: output.Append(link.Url); break;
            case MathInline math: output.Append(math.Content); break;
            case LinkInline link:
                foreach (var child in link) AppendInline(child, output, source);
                if (!link.IsImage && Uri.TryCreate(link.Url, UriKind.Absolute, out var url) && url.Scheme is "http" or "https")
                    output.Append(" (").Append(link.Url).Append(')');
                break;
            case ContainerInline container:
                foreach (var child in container) AppendInline(child, output, source);
                break;
            default: AppendSource(inline, output, source); break;
        }
    }

    static void AppendSource(MarkdownObject value, StringBuilder output, string source)
    {
        if (value.Span.Start >= 0 && value.Span.End >= value.Span.Start && value.Span.End < source.Length)
            output.Append(source, value.Span.Start, value.Span.Length);
    }
}
