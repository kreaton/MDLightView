using MarkdownView.Rendering;
using MarkdownView.Services;

namespace MarkdownView.Tests;

public class SanitizeTests
{
    [Theory]
    [InlineData("<p>a</p><script>alert(1)</script>", "<script")]
    [InlineData("<img src=x onerror=\"alert(1)\">", "onerror")]
    [InlineData("<iframe src=\"https://example.com\"></iframe>", "<iframe")]
    [InlineData("<a href=\"javascript:alert(1)\">x</a>", "javascript:")]
    [InlineData("<form action=\"https://example.com\"><input></form>", "<form")]
    [InlineData("<meta http-equiv=\"refresh\" content=\"0;url=https://example.com\">", "<meta")]
    [InlineData("<p data-mdl-link=\"1\">x</p>", "data-mdl-link")]
    public void Removes_dangerous_markup(string html, string forbidden)
    {
        string clean = MarkdownRenderer.Sanitize(html);
        Assert.DoesNotContain(forbidden, clean, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Keeps_ordinary_markup()
    {
        string clean = MarkdownRenderer.Sanitize("<h1 id=\"t\">Title</h1><p><a href=\"https://example.com\">link</a> <code>x</code></p>");
        Assert.Contains("<h1 id=\"t\">Title</h1>", clean);
        Assert.Contains("href=\"https://example.com\"", clean);
        Assert.Contains("<code>x</code>", clean);
    }

    [Theory]
    [InlineData("https://example.com", true)]
    [InlineData("mailto:a@example.com", true)]
    [InlineData("guide.md#intro", true)]
    [InlineData("#section", true)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData(" JavaScript:alert(1)", false)]
    [InlineData("vbscript:msgbox", false)]
    [InlineData("data:text/html,<script>alert(1)</script>", false)]
    public void Checks_urls(string url, bool safe) => Assert.Equal(safe, MarkdownRenderer.IsSafeUrl(url));
}

public class MarkdigTests
{
    [Fact]
    public async Task Renders_tables_task_lists_and_code()
    {
        const string md = "| a | b |\n|---|---|\n| 1 | 2 |\n\n- [x] done\n- [ ] todo\n\n```csharp\nvar x = 1;\n```\n";
        var result = await MarkdownRenderer.RenderAsync(md, RendererKind.Markdig);
        Assert.Null(result.Error);
        Assert.Contains("<table", result.Html);
        Assert.Contains("type=\"checkbox\"", result.Html);
        Assert.Contains("language-csharp", result.Html);
    }

    [Fact]
    public async Task Raw_script_in_markdown_is_removed()
    {
        var result = await MarkdownRenderer.RenderAsync("Hello\n\n<script>alert(1)</script>\n", RendererKind.Markdig);
        Assert.Contains("Hello", result.Html);
        Assert.DoesNotContain("<script", result.Html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Empty_document_renders_empty() =>
        Assert.Equal(string.Empty, (await MarkdownRenderer.RenderAsync(string.Empty, RendererKind.Markdig)).Html);
}

public class FileTypeTests
{
    [Theory]
    [InlineData(@"C:\docs\readme.md", true)]
    [InlineData(@"C:\docs\README.MARKDOWN", true)]
    [InlineData(@"C:\docs\notes.txt", false)]
    [InlineData(@"C:\docs\image.png", false)]
    public void Recognises_markdown(string path, bool expected) => Assert.Equal(expected, Views.FileTypes.IsMarkdown(path));

    [Fact]
    public void Every_associated_extension_opens_as_markdown()
    {
        foreach (string ext in FileAssociation.Extensions)
            Assert.True(Views.FileTypes.IsMarkdown("file" + ext), ext);
    }
}
