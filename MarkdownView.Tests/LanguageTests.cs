using System.Text.RegularExpressions;
using MarkdownView.Services;
using MarkdownView.Views;

namespace MarkdownView.Tests;

public partial class LanguageTests
{
    public static TheoryData<string> Codes()
    {
        var data = new TheoryData<string>();
        foreach (var language in Loc.Languages)
            data.Add(language.Code);
        return data;
    }

    [Theory]
    [MemberData(nameof(Codes))]
    public void Every_language_has_every_string(string code)
    {
        var english = Loc.LoadStrings("en");
        var strings = Loc.LoadStrings(code);
        Assert.NotEmpty(strings);
        Assert.Empty(english.Keys.Except(strings.Keys)); // missing translations
        Assert.Empty(strings.Keys.Except(english.Keys)); // keys English doesn't have
    }

    [Theory]
    [MemberData(nameof(Codes))]
    public void Placeholders_match_english(string code)
    {
        var english = Loc.LoadStrings("en");
        foreach (var (key, text) in Loc.LoadStrings(code))
        {
            // {0}, {1:F1} and {file} must survive translation, and file-dialog filters keep their | count.
            Assert.True(Placeholders(english[key]) == Placeholders(text), $"{code}.json, {key}: placeholders differ from English");
            Assert.True(english[key].Count(c => c == '|') == text.Count(c => c == '|'), $"{code}.json, {key}: filter has a different number of |");
        }
    }

    [Theory]
    [MemberData(nameof(Codes))]
    public void Every_language_has_a_flag(string code) => Assert.NotNull(Flags.For(code));

    [Fact]
    public void Language_codes_are_unique() =>
        Assert.Equal(Loc.Languages.Count, Loc.Languages.Select(l => l.Code).Distinct().Count());

    private static string Placeholders(string text) =>
        string.Join(' ', PlaceholderRegex().Matches(text).Select(m => m.Value).Order());

    [GeneratedRegex(@"\{[^}]*\}")]
    private static partial Regex PlaceholderRegex();
}
