using System;
using AngleSharp.Dom;
using BRIK.Application.Abstractions;
using Ganss.Xss;
using Markdig;
using Markdig.Extensions.EmphasisExtras;

namespace BRIK.Infrastructure.Text
{
    /// <summary>
    /// Markdown → safe HTML in two independent layers:
    /// 1. Markdig with <c>DisableHtml()</c>: raw HTML inside the Markdown is escaped as text;
    /// 2. HtmlSanitizer with a minimal allowlist (no img, no style/class/on*, only http/https links),
    ///    so even a Markdig bug or a crafted link cannot produce executable markup.
    /// </summary>
    /// <remarks>
    /// Thread-safe, registered as a singleton: a built <see cref="MarkdownPipeline"/> is immutable and
    /// thread-safe (Markdig docs), and <c>HtmlSanitizer.Sanitize</c>
    /// is thread-safe as long as its configuration is not changed after construction. Both are configured
    /// only in the constructor and never exposed; the PostProcessNode handler is stateless.
    /// </remarks>
    public sealed class MarkdigMarkdownRenderer : IMarkdownRenderer
    {
        private const string LinkRel = "noopener noreferrer nofollow";

        private static readonly string[] AllowedTags =
        {
            "p", "br", "hr", "h1", "h2", "h3", "h4", "h5", "h6",
            "strong", "em", "del", "code", "pre",
            "ul", "ol", "li", "blockquote",
            "table", "thead", "tbody", "tr", "th", "td",
            "a"
        };

        private readonly MarkdownPipeline _pipeline;
        private readonly HtmlSanitizer _sanitizer;

        public MarkdigMarkdownRenderer()
        {
            _pipeline = new MarkdownPipelineBuilder()
                .DisableHtml()
                .UseEmphasisExtras(EmphasisExtraOptions.Strikethrough)
                .UsePipeTables()
                .UseAutoLinks()
                .Build();

            _sanitizer = CreateSanitizer();
        }

        public string RenderToSafeHtml(string markdown)
        {
            if (string.IsNullOrEmpty(markdown)) return string.Empty;

            string html = Markdown.ToHtml(markdown, _pipeline);
            return _sanitizer.Sanitize(html);
        }

        private static HtmlSanitizer CreateSanitizer()
        {
            var sanitizer = new HtmlSanitizer();

            sanitizer.AllowedTags.Clear();
            foreach (string tag in AllowedTags) sanitizer.AllowedTags.Add(tag);

            sanitizer.AllowedAttributes.Clear();
            sanitizer.AllowedAttributes.Add("href");
            sanitizer.AllowedAttributes.Add("align");   // legacy table alignment only; style is never kept

            sanitizer.UriAttributes.Clear();
            sanitizer.UriAttributes.Add("href");

            sanitizer.AllowedSchemes.Clear();
            sanitizer.AllowedSchemes.Add("http");
            sanitizer.AllowedSchemes.Add("https");

            sanitizer.AllowedCssProperties.Clear();
            sanitizer.AllowedAtRules.Clear();
            sanitizer.AllowedClasses.Clear();
            sanitizer.AllowDataAttributes = false;
            sanitizer.AllowCssCustomProperties = false;

            // A disallowed wrapper (e.g. sub/mark) keeps its text instead of silently dropping content.
            sanitizer.KeepChildNodes = true;

            sanitizer.PostProcessNode += AddSafeLinkRel;
            return sanitizer;
        }

        // Every surviving link points to http/https (or is relative); treat all as external: no opener, no referrer, no SEO credit.
        private static void AddSafeLinkRel(object sender, PostProcessNodeEventArgs e)
        {
            var element = e.Node as IElement;
            if (element == null) return;
            if (!string.Equals(element.LocalName, "a", StringComparison.OrdinalIgnoreCase)) return;
            if (!element.HasAttribute("href")) return;

            element.SetAttribute("rel", LinkRel);
        }
    }
}
