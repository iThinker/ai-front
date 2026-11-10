using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using AIFront.Core;
using Markdig;
using Markdig.Extensions.Mathematics;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Renderers.Html.Inlines;
using Markdig.Syntax.Inlines;

static class ResponsePresentation
{
    static readonly MarkdownPipeline Pipeline = AssistantContentNormalizer.CreateMarkdownPipeline();
    static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static JsonNode State(AiFrontState state)
    {
        var result = JsonSerializer.SerializeToNode(state, JsonOptions)!;
        var messages = result["messages"]!.AsArray();
        foreach (var message in messages)
        {
            if (message!["role"]!.GetValue<string>() == "assistant" &&
                message["format"]?.GetValue<string>() == "markdown")
                message["html"] = Render(message["text"]!.GetValue<string>());
        }
        return result;
    }

    static string Render(string markdown)
    {
        using var writer = new StringWriter();
        var renderer = new HtmlRenderer(writer);
        Pipeline.Setup(renderer);
        renderer.ObjectRenderers.Replace<LinkInlineRenderer>(new SafeLinkRenderer());
        renderer.ObjectRenderers.Replace<AutolinkInlineRenderer>(new SafeAutolinkRenderer());
        renderer.ObjectRenderers.Replace<HtmlMathInlineRenderer>(new LiteralMathInlineRenderer());
        renderer.ObjectRenderers.Replace<HtmlMathBlockRenderer>(new LiteralMathBlockRenderer());
        renderer.Render(Markdown.Parse(markdown, Pipeline));
        return writer.ToString();
    }

    static bool IsWebLink(string? value) => Uri.TryCreate(value, UriKind.Absolute, out var url) &&
        url.Scheme is "https" or "http";

    sealed class SafeLinkRenderer : HtmlObjectRenderer<LinkInline>
    {
        protected override void Write(HtmlRenderer renderer, LinkInline link)
        {
            var clickable = !link.IsImage && IsWebLink(link.Url);
            if (clickable)
                renderer.Write("<a href=\"").WriteEscapeUrl(link.Url).Write("\">");
            renderer.WriteChildren(link);
            if (clickable) renderer.Write("</a>");
        }
    }

    sealed class SafeAutolinkRenderer : HtmlObjectRenderer<AutolinkInline>
    {
        protected override void Write(HtmlRenderer renderer, AutolinkInline link)
        {
            var clickable = !link.IsEmail && IsWebLink(link.Url);
            if (clickable)
                renderer.Write("<a href=\"").WriteEscapeUrl(link.Url).Write("\">");
            renderer.WriteEscape(link.Url);
            if (clickable) renderer.Write("</a>");
        }
    }

    sealed class LiteralMathInlineRenderer : HtmlObjectRenderer<MathInline>
    {
        protected override void Write(HtmlRenderer renderer, MathInline math) =>
            renderer.Write("<code>").WriteEscape(math.Content.ToString()).Write("</code>");
    }

    sealed class LiteralMathBlockRenderer : HtmlObjectRenderer<MathBlock>
    {
        protected override void Write(HtmlRenderer renderer, MathBlock math) =>
            renderer.Write("<pre><code>").WriteEscape(math.Lines.ToString()).Write("</code></pre>");
    }
}
