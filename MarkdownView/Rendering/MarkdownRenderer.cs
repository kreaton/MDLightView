using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using HtmlAgilityPack;
using Markdig;
using MarkdownView.Services;

namespace MarkdownView.Rendering;

public sealed record RenderResult(string Html, string? Error = null, bool IsNetworkError = false, bool FromCache = false)
{
    public bool Success => Error is null;
}

/// <summary>
/// Turns Markdown into sanitized HTML, locally with Markdig or through the GitHub Markdown API.
/// The page's Content-Security-Policy is the second line of defense; this sanitizer is the first.
/// </summary>
public static partial class MarkdownRenderer
{
    private static readonly HashSet<string> BlockedTags = new(StringComparer.OrdinalIgnoreCase)
    {
        "script", "iframe", "frame", "frameset", "object", "embed", "applet", "form",
        "meta", "base", "link", "style", "portal", "noscript"
    };

    private static readonly HashSet<string> UrlAttributes = new(StringComparer.OrdinalIgnoreCase)
    {
        "href", "src", "xlink:href", "action", "formaction", "poster", "background", "cite"
    };

    private static readonly string[] SafeDataImagePrefixes =
    [
        "data:image/png;base64,", "data:image/jpeg;base64,", "data:image/jpg;base64,",
        "data:image/gif;base64,", "data:image/webp;base64,", "data:image/avif;base64,"
    ];

    private static readonly HttpClient Http = CreateHttpClient();
    private static readonly MarkdownCache Cache = new();
    private static MarkdownPipeline? _pipeline;
    private static bool _pipelineHardBreaks;

    public static MarkdownCache GitHubCache => Cache;

    /// <summary>Deep Research exports leave private-use citation markers in the text.</summary>
    [GeneratedRegex(@"\uE200cite(?:\uE202[^\uE200\uE201\r\n]+)+\uE201")]
    private static partial Regex CitationMarkers();

    public static async Task<RenderResult> RenderAsync(string markdown, RendererKind renderer, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(markdown))
            return new RenderResult(string.Empty);

        markdown = CitationMarkers().Replace(markdown, string.Empty);
        return renderer == RendererKind.GitHub
            ? await RenderWithGitHubAsync(markdown, cancellationToken)
            : RenderWithMarkdig(markdown);
    }

    private static MarkdownPipeline Pipeline
    {
        get
        {
            bool hardBreaks = Settings.Current.HardLineBreaks;
            if (_pipeline is null || _pipelineHardBreaks != hardBreaks)
            {
                var builder = new MarkdownPipelineBuilder()
                    .UseAdvancedExtensions()
                    .UseAutoLinks()
                    .UseTaskLists()
                    // ASCII smileys would break table alignments such as ---:
                    .UseEmojiAndSmiley(false)
                    .UseAutoIdentifiers();
                if (hardBreaks)
                    builder.UseSoftlineBreakAsHardlineBreak();
                _pipeline = builder.Build();
                _pipelineHardBreaks = hardBreaks;
            }
            return _pipeline;
        }
    }

    private static RenderResult RenderWithMarkdig(string markdown)
    {
        try
        {
            return new RenderResult(Sanitize(Markdown.ToHtml(markdown, Pipeline)));
        }
        catch (Exception ex)
        {
            return new RenderResult(PlainText(markdown), ex.Message);
        }
    }

    private static async Task<RenderResult> RenderWithGitHubAsync(string markdown, CancellationToken cancellationToken)
    {
        if (Cache.TryGet(markdown, out string cached))
            return new RenderResult(cached, FromCache: true);

        try
        {
            using var response = await Http.PostAsJsonAsync(
                "https://api.github.com/markdown", new { text = markdown, mode = "gfm" }, cancellationToken);

            if (response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests)
                return new RenderResult(PlainText(markdown), Loc.Get("ErrGitHubRateLimit"), IsNetworkError: true);

            response.EnsureSuccessStatusCode();
            string html = Sanitize(await response.Content.ReadAsStringAsync(cancellationToken));
            Cache.Set(markdown, html);
            return new RenderResult(html);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new RenderResult(PlainText(markdown), Loc.Get("ErrGitHubTimeout"), IsNetworkError: true);
        }
        catch (HttpRequestException ex)
        {
            return new RenderResult(PlainText(markdown), ex.Message, IsNetworkError: true);
        }
    }

    private static string PlainText(string markdown) => "<pre class='mdl-plain'>" + WebUtility.HtmlEncode(markdown) + "</pre>";

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        var version = typeof(MarkdownRenderer).Assembly.GetName().Version ?? new Version(1, 0);
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"MarkdownView/{version.ToString(3)}");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    internal static string Sanitize(string html)
    {
        if (string.IsNullOrWhiteSpace(html))
            return string.Empty;

        var doc = new HtmlDocument { OptionFixNestedTags = true, OptionAutoCloseOnEnd = true };
        doc.LoadHtml(html);

        var nodes = doc.DocumentNode.SelectNodes("//*");
        if (nodes is null)
            return doc.DocumentNode.InnerHtml;

        foreach (var node in nodes.ToList())
        {
            if (BlockedTags.Contains(node.Name))
            {
                node.Remove();
                continue;
            }

            for (int i = node.Attributes.Count - 1; i >= 0; i--)
            {
                var attribute = node.Attributes[i];
                string name = attribute.Name;

                if (name.StartsWith("on", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("srcdoc", StringComparison.OrdinalIgnoreCase) ||
                    name.StartsWith("data-mdl", StringComparison.OrdinalIgnoreCase))
                {
                    node.Attributes.Remove(attribute);
                    continue;
                }

                if (UrlAttributes.Contains(name))
                {
                    string value = HtmlEntity.DeEntitize(attribute.Value ?? string.Empty).Trim();
                    if (IsSafeUrl(value))
                        node.SetAttributeValue(name, value);
                    else
                        node.Attributes.Remove(attribute);
                    continue;
                }

                if (name.Equals("style", StringComparison.OrdinalIgnoreCase))
                {
                    string normalized = new string((attribute.Value ?? string.Empty)
                        .Where(c => !char.IsWhiteSpace(c)).ToArray()).ToLowerInvariant();
                    if (normalized.Contains("expression(") || normalized.Contains("javascript:") ||
                        normalized.Contains("vbscript:") || normalized.Contains("url(") ||
                        normalized.Contains("position:fixed") || normalized.Contains("@import"))
                    {
                        node.Attributes.Remove(attribute);
                    }
                }
            }
        }

        return doc.DocumentNode.InnerHtml;
    }

    internal static bool IsSafeUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return true;

        if (url.StartsWith('#') || url.StartsWith('/') || url.StartsWith("./", StringComparison.Ordinal) ||
            url.StartsWith("../", StringComparison.Ordinal))
            return true;

        // Absolute Windows paths, e.g. C:\docs\readme.md
        if (url.Length >= 3 && char.IsLetter(url[0]) && url[1] == ':' && (url[2] == '\\' || url[2] == '/'))
            return true;

        if (Uri.TryCreate(url, UriKind.Absolute, out var absolute))
        {
            return absolute.Scheme.ToLowerInvariant() switch
            {
                "http" or "https" or "mailto" or "file" => true,
                "data" => SafeDataImagePrefixes.Any(p => url.StartsWith(p, StringComparison.OrdinalIgnoreCase)),
                _ => false
            };
        }

        // A relative URL without a scheme.
        return !url.Contains(':');
    }
}
