using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Infrastructure.Text;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BRIK.Tests.Infrastructure.Text
{
    public class MarkdigMarkdownRendererTests
    {
        private readonly IMarkdownRenderer _sut = new MarkdigMarkdownRenderer();

        [Theory]
        [InlineData("### Ví dụ", "<h3>Ví dụ</h3>")]
        [InlineData("**x**", "<strong>x</strong>")]
        [InlineData("*x*", "<em>x</em>")]
        [InlineData("`c`", "<code>c</code>")]
        [InlineData("~~x~~", "<del>x</del>")]
        [InlineData("> q", "<blockquote>")]
        [InlineData("- a\n- b", "<ul>")]
        [InlineData("1. a\n2. b", "<ol>")]
        [InlineData("Cho mảng số nguyên, tính tổng đường chéo", "Cho mảng số nguyên, tính tổng đường chéo")]
        public void Render_Markdown_ProducesExpectedHtml(string md, string expected)
        {
            Assert.Contains(expected, _sut.RenderToSafeHtml(md));
        }

        [Fact]
        public void Render_List_ContainsLi()
        {
            string html = _sut.RenderToSafeHtml("- a\n- b");
            Assert.Contains("<li>a</li>", html);
            Assert.Contains("<li>b</li>", html);
        }

        [Fact]
        public void Render_FencedCode_ProducesPreCode()
        {
            string html = _sut.RenderToSafeHtml("```\nint x = 1;\n```");
            Assert.Contains("<pre><code>", html);
            Assert.Contains("int x = 1;", html);
        }

        [Fact]
        public void Render_PipeTable_ProducesTable()
        {
            string html = _sut.RenderToSafeHtml("| a | b |\n|---|---|\n| 1 | 2 |");
            Assert.Contains("<table>", html);
            Assert.Contains("<th>a</th>", html);
            Assert.Contains("<td>2</td>", html);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void Render_NullOrEmpty_ReturnsEmpty(string md)
        {
            Assert.Equal(string.Empty, _sut.RenderToSafeHtml(md));
        }

        [Theory]
        [InlineData("   ")]
        [InlineData("\n\t \n")]
        public void Render_Whitespace_ProducesNoVisibleContent(string md)
        {
            Assert.Equal(string.Empty, _sut.RenderToSafeHtml(md).Trim());
        }

        [Theory]
        [InlineData("<script>alert(1)</script>")]
        [InlineData("<img src=x onerror=alert(1)>")]
        [InlineData("<b onclick=x>t</b>")]
        [InlineData("[x](javascript:alert(1))")]
        [InlineData("[x](JaVaScRiPt:alert(1))")]
        [InlineData("[x](&#106;avascript:alert(1))")]
        [InlineData("[x](data:text/html,<script>alert(1)</script>)")]
        [InlineData("[x](vbscript:msgbox(1))")]
        [InlineData("![i](http://a/b.png)")]
        [InlineData("<iframe src=\"http://evil\"></iframe>")]
        [InlineData("<a href=\"x\" style=\"color:red\" onclick=\"x()\">t</a>")]
        [InlineData("<svg onload=alert(1)>")]
        [InlineData("<a href=\"javascript:alert(1)\">t</a>")]
        public void Render_XssPayload_ProducesNoExecutableMarkup(string md)
        {
            string html = _sut.RenderToSafeHtml(md).ToLowerInvariant();

            Assert.DoesNotContain("<script", html);
            Assert.DoesNotContain("<img", html);
            Assert.DoesNotContain("<iframe", html);
            Assert.DoesNotContain("<svg", html);
            // Escaped text such as "&lt;b onclick=x&gt;" is harmless; only real tags matter.
            Assert.DoesNotMatch(new Regex(@"<[^>]*\s(on\w+|style|class|id|src|data-\w+)\s*=", RegexOptions.IgnoreCase), html);
            Assert.DoesNotMatch(new Regex(@"<a[^>]*href\s*=\s*""\s*(javascript|data|vbscript)", RegexOptions.IgnoreCase), html);
        }

        [Fact]
        public void Render_RawHtmlTag_IsEscapedAsText()
        {
            string html = _sut.RenderToSafeHtml("<script>alert(1)</script>");
            Assert.DoesNotContain("<script", html);
        }

        [Theory]
        [InlineData("[x](http://example.com/a)", "http://example.com/a")]
        [InlineData("[x](https://example.com/a?q=1)", "https://example.com/a?q=1")]
        public void Render_HttpLink_KeepsHrefAndAddsRel(string md, string href)
        {
            string html = _sut.RenderToSafeHtml(md);
            Assert.Contains("href=\"" + href + "\"", html);
            Assert.Contains("rel=\"noopener noreferrer nofollow\"", html);
        }

        [Fact]
        public void Render_AutoLink_GetsRel()
        {
            string html = _sut.RenderToSafeHtml("see https://example.com now");
            Assert.Contains("href=\"https://example.com\"", html);
            Assert.Contains("rel=\"noopener noreferrer nofollow\"", html);
        }

        [Fact]
        public void Render_ParallelCalls_AreDeterministic()
        {
            const string md = "# T\n\n**b** [l](https://a.com)\n\n| a | b |\n|---|---|\n| 1 | 2 |\n\n<script>x</script>";
            string expected = _sut.RenderToSafeHtml(md);
            var results = new System.Collections.Concurrent.ConcurrentBag<string>();

            Parallel.For(0, 200, i => results.Add(_sut.RenderToSafeHtml(md)));

            Assert.Equal(200, results.Count);
            foreach (string r in results) Assert.Equal(expected, r);
        }

        [Fact]
        public void AddMarkdownRendering_RegistersSingletonMarkdigRenderer()
        {
            var services = new ServiceCollection();
            services.AddMarkdownRendering();

            ServiceDescriptor d = Assert.Single(services, s => s.ServiceType == typeof(IMarkdownRenderer));
            Assert.Equal(ServiceLifetime.Singleton, d.Lifetime);

            using (var provider = services.BuildServiceProvider())
            {
                var a = provider.GetRequiredService<IMarkdownRenderer>();
                Assert.IsType<MarkdigMarkdownRenderer>(a);
                Assert.Same(a, provider.GetRequiredService<IMarkdownRenderer>());
            }
        }

        [Fact]
        public void AddMarkdownRendering_NullServices_Throws()
        {
            Assert.Throws<System.ArgumentNullException>(
                () => MarkdownRenderingServiceCollectionExtensions.AddMarkdownRendering(null));
        }
    }
}
