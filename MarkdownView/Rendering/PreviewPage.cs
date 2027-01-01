using System.Globalization;
using System.Net;
using System.Text;
using HtmlAgilityPack;
using MarkdownView.Services;

namespace MarkdownView.Rendering;

/// <summary>
/// One rendered document page. Local links and images are replaced by opaque IDs, so the
/// page never sees file paths: the app resolves the IDs when a link is clicked or an image loads.
/// </summary>
public sealed class PreviewPage
{
    public const string Host = "https://app.markdownview.invalid/";
    public const string PagePrefix = Host + "page/";
    public const string ImagePrefix = Host + "img/";
    public const string AssetPrefix = Host + "assets/";

    private static readonly Dictionary<string, string> ImageTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".avif"] = "image/avif", [".bmp"] = "image/bmp", [".gif"] = "image/gif", [".ico"] = "image/x-icon",
        [".jpeg"] = "image/jpeg", [".jpg"] = "image/jpeg", [".png"] = "image/png",
        [".svg"] = "image/svg+xml", [".webp"] = "image/webp"
    };

    private static readonly Lazy<string> Script = new(() => ReadResource("MarkdownView.preview.js"));
    private static readonly Lazy<string> Styles = new(() => ReadResource("MarkdownView.preview.css"));

    private readonly List<Uri> _links = [];
    private readonly List<Uri> _images = [];
    private readonly Uri _documentUri;

    public string Token { get; } = Guid.NewGuid().ToString("N");
    public string DocumentPath { get; }
    public string Html { get; private set; } = string.Empty;
    public string ContentSecurityPolicy { get; private set; } = string.Empty;
    public string Url => PagePrefix + Token;

    private PreviewPage(string documentPath)
    {
        DocumentPath = Path.GetFullPath(documentPath);
        // An explicit file URI keeps percent escapes and fragments in relative Markdown URLs.
        _documentUri = new Uri(new Uri(DocumentPath).AbsoluteUri);
    }

    public bool TryGetLink(int id, out Uri uri) => TryGet(_links, id, out uri);

    public bool TryGetImage(int id, out Uri uri) => TryGet(_images, id, out uri);

    private static bool TryGet(List<Uri> list, int id, out Uri uri)
    {
        uri = null!;
        if (id < 0 || id >= list.Count)
            return false;
        uri = list[id];
        return true;
    }

    public static bool TryGetImageType(string path, out string contentType)
    {
        contentType = string.Empty;
        // Windows accepts characters in URI paths that cannot occur in a file name.
        return path.IndexOfAny(Path.GetInvalidPathChars()) < 0 &&
               ImageTypes.TryGetValue(Path.GetExtension(path), out contentType!);
    }

    public static PreviewPage Build(string documentPath, RenderResult result, bool dark)
    {
        var settings = Settings.Current;
        var page = new PreviewPage(documentPath);
        string body = page.RewriteLocalResources(result.Html);

        if (!result.Success)
        {
            string title = result.IsNetworkError ? Loc.Get("ErrGitHubTitle") : Loc.Get("ErrRenderTitle");
            body = "<div class='mdl-error' role='alert'><strong>" + WebUtility.HtmlEncode(title) + "</strong>" +
                   WebUtility.HtmlEncode(result.Error ?? string.Empty) + "<br>" +
                   WebUtility.HtmlEncode(Loc.Get("ErrShownAsText")) + "</div>" + body;
        }

        string nonce = page.Token;
        string remoteImages = settings.RemoteImages ? " https: http:" : string.Empty;
        page.ContentSecurityPolicy =
            "default-src 'none'; " +
            "img-src 'self' data:" + remoteImages + "; " +
            "style-src 'self' 'unsafe-inline'; " +
            "script-src 'nonce-" + nonce + "'; " +
            "font-src 'self' data:; connect-src 'none'; media-src 'none'; " +
            "object-src 'none'; frame-src 'none'; base-uri 'none'; form-action 'none';";

        static string Attr(string value) => WebUtility.HtmlEncode(value);

        var html = new StringBuilder(body.Length + 4096);
        html.Append("<!doctype html>\n<html lang='").Append(Attr(Loc.HtmlLanguage)).Append("'>\n<head>\n<meta charset='utf-8'>\n")
            .Append("<meta name='color-scheme' content='").Append(dark ? "dark" : "light").Append("'>\n")
            .Append("<title>").Append(WebUtility.HtmlEncode(Path.GetFileName(documentPath))).Append("</title>\n")
            .Append("<style>\n").Append(Styles.Value).Append("\n</style>\n");

        if (settings.SyntaxHighlighting)
        {
            html.Append("<link rel='stylesheet' href='").Append(AssetPrefix)
                .Append(dark ? "HighlightJs/github-dark.min.css" : "HighlightJs/github.min.css").Append("'>\n")
                .Append("<script defer nonce='").Append(nonce).Append("' src='").Append(AssetPrefix)
                .Append("HighlightJs/highlight.min.js'></script>\n");
        }

        html.Append("<script nonce='").Append(nonce).Append('\'')
            .Append(" data-theme='").Append(dark ? "dark" : "default").Append('\'')
            .Append(" data-mermaid='").Append(settings.MermaidDiagrams ? AssetPrefix + "Mermaid/mermaid.min.js" : string.Empty).Append('\'')
            .Append(" data-diagram-label='").Append(Attr(Loc.Get("MermaidLabel"))).Append('\'')
            .Append(" data-mermaid-error='").Append(Attr(Loc.Get("MermaidError"))).Append('\'')
            .Append(" data-copy='").Append(Attr(Loc.Get("CodeCopy"))).Append('\'')
            .Append(" data-copied='").Append(Attr(Loc.Get("CodeCopied"))).Append("'>\n")
            .Append(Script.Value).Append("\n</script>\n</head>\n")
            .Append("<body class='markdown-body").Append(dark ? " dark" : string.Empty).Append("'>\n")
            .Append(body)
            .Append("\n</body>\n</html>");

        page.Html = html.ToString();
        return page;
    }

    private string RewriteLocalResources(string html)
    {
        var document = new HtmlDocument();
        document.LoadHtml(html);
        var nodes = document.DocumentNode.SelectNodes("//a[@href] | //img[@src]");
        if (nodes is null)
            return html;

        foreach (var node in nodes)
        {
            bool isImage = node.Name == "img";
            string attribute = isImage ? "src" : "href";
            string value = HtmlEntity.DeEntitize(node.GetAttributeValue(attribute, string.Empty)).Trim();
            if (!TryResolveLocal(value, out var uri))
                continue;

            if (isImage)
            {
                if (!TryGetImageType(uri.LocalPath, out _))
                {
                    node.Attributes.Remove("src");
                    continue;
                }
                node.SetAttributeValue("src", ImagePrefix + Token + "/" + _images.Count.ToString(CultureInfo.InvariantCulture));
                _images.Add(uri);
            }
            else
            {
                node.SetAttributeValue("data-mdl-link", _links.Count.ToString(CultureInfo.InvariantCulture));
                // Keep the real address so "Copy link" and PDF exports show where the link points.
                node.SetAttributeValue("href", uri.AbsoluteUri);
                _links.Add(uri);
            }
        }

        return document.DocumentNode.InnerHtml;
    }

    private bool TryResolveLocal(string value, out Uri uri)
    {
        uri = null!;
        if (value.Length == 0 || value[0] == '#' || value[0] == '?' || value.StartsWith("//", StringComparison.Ordinal))
            return false;

        // Only file links, and never to a different network host than the document's own.
        return Uri.TryCreate(_documentUri, value, out uri!) && uri.IsFile &&
               (!uri.IsUnc || string.Equals(uri.Host, _documentUri.Host, StringComparison.OrdinalIgnoreCase));
    }

    private static string ReadResource(string name)
    {
        using var stream = typeof(PreviewPage).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException("Missing resource " + name);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
