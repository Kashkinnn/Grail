using Grail.Application.Services;
using Grail.Infrastructure.Services;

namespace Grail.Tests;

public sealed class FtsAndSanitizerTests
{
    [Theory]
    [InlineData("C#", "\"csharp\"*")]
    [InlineData("c++", "\"cpp\"*")]
    [InlineData("c# delegates", "\"csharp\"* \"delegates\"*")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData("***", "")]
    [InlineData("AND OR NOT NEAR", "")]
    [InlineData("A*", "\"A\"*")]
    [InlineData("-unity", "\"-unity\"*")]
    [InlineData("foo:bar", "\"foo\"* \"bar\"*")]
    [InlineData("\"unclosed", "\"unclosed\"*")]
    [InlineData("🎮🔥", "")]
    public void SanitizeForMatch_HandlesNormalAndAdversarialInputs(string input, string expected)
    {
        var actual = FtsQuerySanitizer.SanitizeForMatch(input);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void SanitizeForMatch_TruncatesLongQueriesSafely()
    {
        var longInput = new string('a', 500);
        var result = FtsQuerySanitizer.SanitizeForMatch(longInput);
        Assert.True(result.Length <= 205);
    }

    [Fact]
    public void MarkdownService_BlocksRawHtmlAndUnsafeLinks()
    {
        var md = new MarkdownService();
        var html = md.RenderSafeHtml("""
            Hello <script>alert(1)</script> <img src=x onerror=alert(1)>
            [bad1](javascript:alert(1))
            [bad2](data:text/html,<script>alert(1)</script>)
            [good](https://docs.godotengine.org/)
            """);

        Assert.DoesNotContain("<script>", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<img", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("&lt;script&gt;", html);
        Assert.DoesNotContain("javascript:", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("data:text/html", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("https://docs.godotengine.org/", html);
    }

    [Fact]
    public void CodeSyntaxHighlighter_ProducesHighlightedLinesAndEscapesHtml()
    {
        var lines = CodeSyntaxHighlighter.HighlightLines("""
            // Comment <script>
            public class Player : MonoBehaviour
            {
                private float _speed = 10.5f;
            }
            """);

        Assert.Equal(5, lines.Count);
        Assert.Contains("tok-cmt", lines[0]);
        Assert.DoesNotContain("<script>", lines[0]);
        Assert.Contains("tok-kw", lines[1]);
        Assert.Contains("tok-type", lines[1]);
        Assert.Contains("tok-num", lines[3]);
    }
}
