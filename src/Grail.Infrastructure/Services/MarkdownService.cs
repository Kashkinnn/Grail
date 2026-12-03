using Grail.Core.Interfaces;
using Markdig;
using Markdig.Renderers;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Grail.Infrastructure.Services;

public sealed class MarkdownService : IMarkdownService
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .DisableHtml()
        .Build();

    public string RenderSafeHtml(string markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
            return string.Empty;

        var document = Markdown.Parse(markdown, Pipeline);

        // Sanitize link URIs to block javascript:, data:, and vbscript: schemes
        foreach (var link in document.Descendants().OfType<LinkInline>())
        {
            if (string.IsNullOrWhiteSpace(link.Url))
                continue;

            var url = link.Url.Trim();
            if (!IsSafeUrl(url))
            {
                link.Url = "#blocked-unsafe-url";
            }
        }

        using var writer = new StringWriter();
        var renderer = new HtmlRenderer(writer);
        Pipeline.Setup(renderer);
        renderer.Render(document);
        writer.Flush();
        return writer.ToString();
    }

    private static bool IsSafeUrl(string url)
    {
        if (url.StartsWith('/') || url.StartsWith('#'))
            return true;

        if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase) ||
                   uri.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }
}
