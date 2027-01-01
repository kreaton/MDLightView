using MarkdownView.Views;

namespace MarkdownView.Tests;

public class DocumentTests
{
    [Theory]
    [InlineData("# Meeting notes\n\nText", "Meeting notes.md")]
    [InlineData("Intro line\r\n\r\n## Plan: Q1/Q2 ##\r\n", "Plan Q1 Q2.md")]
    [InlineData("No heading here\nat all", null)]
    [InlineData("#\n", null)]
    public void Suggests_a_file_name_from_the_first_heading(string text, string? expected) =>
        Assert.Equal(expected, DocumentView.SuggestFileName(text));
}
