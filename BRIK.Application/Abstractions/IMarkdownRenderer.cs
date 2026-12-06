namespace BRIK.Application.Abstractions
{
    /// <summary>
    /// Turns Markdown written by an admin (problem statements) into HTML that is safe to emit
    /// without further encoding. Implementations must both escape raw HTML in the source and
    /// sanitize the generated HTML against a strict allowlist (defence in depth).
    /// </summary>
    public interface IMarkdownRenderer
    {
        /// <summary>Renders <paramref name="markdown"/> to sanitized HTML; null or empty input returns <see cref="string.Empty"/>.</summary>
        string RenderToSafeHtml(string markdown);
    }
}
