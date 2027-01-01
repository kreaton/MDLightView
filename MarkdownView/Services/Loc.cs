using System.Globalization;
using System.Text.Json;
using System.Windows.Markup;

namespace MarkdownView.Services;

/// <summary>A language the interface can be shown in. Its strings are in Languages\{Code}.json.</summary>
/// <param name="AiTranslated">True when no native speaker has checked the translation yet.</param>
public sealed record LanguageInfo(LanguagePreference Id, string Code, string NativeName, bool AiTranslated = false);

/// <summary>
/// UI strings, one JSON file per language in the Languages folder (embedded in the exe).
/// Chosen once at startup. A key a language lacks falls back to English.
/// </summary>
public static class Loc
{
    /// <summary>Every language, in the order the Settings dropdown shows them.</summary>
    public static IReadOnlyList<LanguageInfo> Languages { get; } =
    [
        new(LanguagePreference.English, "en", "English"),
        new(LanguagePreference.Danish, "da", "Dansk"),
        new(LanguagePreference.German, "de", "Deutsch", AiTranslated: true),
        new(LanguagePreference.Spanish, "es", "Español", AiTranslated: true),
        new(LanguagePreference.French, "fr", "Français", AiTranslated: true),
        new(LanguagePreference.Italian, "it", "Italiano"),
        new(LanguagePreference.Dutch, "nl", "Nederlands", AiTranslated: true),
        new(LanguagePreference.Norwegian, "nb", "Norsk", AiTranslated: true),
        new(LanguagePreference.Polish, "pl", "Polski", AiTranslated: true),
        new(LanguagePreference.Swedish, "sv", "Svenska", AiTranslated: true),
    ];

    private static Dictionary<string, string> _strings = [];
    private static Dictionary<string, string> _english = [];

    public static LanguageInfo Current { get; private set; } = Languages[0];

    public static string HtmlLanguage => Current.Code;

    public static void Initialize(LanguagePreference preference)
    {
        Current = Resolve(preference);
        _english = LoadStrings("en");
        _strings = Current.Code == "en" ? _english : LoadStrings(Current.Code);
    }

    /// <summary>The language a preference stands for; Auto follows the Windows display language.</summary>
    public static LanguageInfo Resolve(LanguagePreference preference)
    {
        if (preference != LanguagePreference.Auto)
            return Languages.FirstOrDefault(l => l.Id == preference) ?? Languages[0];

        string windows = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        if (windows is "no" or "nn")
            windows = "nb"; // Norwegian Nynorsk and the neutral "no" get Bokmål
        return Languages.FirstOrDefault(l => l.Code == windows) ?? Languages[0];
    }

    internal static Dictionary<string, string> LoadStrings(string code)
    {
        using var stream = typeof(Loc).Assembly.GetManifestResourceStream($"MarkdownView.Languages.{code}.json");
        if (stream is null)
            return [];
        return JsonSerializer.Deserialize<Dictionary<string, string>>(stream) ?? [];
    }

    public static string Get(string key) =>
        _strings.TryGetValue(key, out var s) || _english.TryGetValue(key, out s) ? s : key;

    public static string Format(string key, params object[] args) =>
        string.Format(CultureInfo.CurrentCulture, Get(key), args);
}

/// <summary>XAML access to UI strings: <c>Text="{l:Loc Open}"</c>.</summary>
[MarkupExtensionReturnType(typeof(string))]
public sealed class LocExtension(string key) : MarkupExtension
{
    public string Key { get; set; } = key;

    public override object ProvideValue(IServiceProvider serviceProvider) => Loc.Get(Key);
}
