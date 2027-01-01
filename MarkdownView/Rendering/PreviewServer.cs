using System.Globalization;
using System.Text;
using Microsoft.Web.WebView2.Core;

namespace MarkdownView.Rendering;

/// <summary>
/// Answers the WebView2 requests for the app's private host: preview pages,
/// bundled scripts and styles, and the local images a page refers to.
/// </summary>
public static class PreviewServer
{
    private static readonly Dictionary<string, PreviewPage> Pages = [];

    private static readonly Dictionary<string, string> Assets = new(StringComparer.Ordinal)
    {
        ["Mermaid/mermaid.min.js"] = "text/javascript",
        ["HighlightJs/highlight.min.js"] = "text/javascript",
        ["HighlightJs/github.min.css"] = "text/css",
        ["HighlightJs/github-dark.min.css"] = "text/css"
    };

    private static Task<CoreWebView2Environment>? _environmentTask;

    /// <summary>One browser environment shared by every tab.</summary>
    public static async Task<CoreWebView2Environment> GetEnvironmentAsync()
    {
        _environmentTask ??= CoreWebView2Environment.CreateAsync(
            null, Path.Combine(Services.Settings.DataFolder, "WebView2"));
        try
        {
            return await _environmentTask;
        }
        catch
        {
            _environmentTask = null; // let a later tab try again, e.g. after the runtime is installed
            throw;
        }
    }

    public static bool IsRuntimeInstalled()
    {
        try
        {
            return !string.IsNullOrEmpty(CoreWebView2Environment.GetAvailableBrowserVersionString());
        }
        catch (WebView2RuntimeNotFoundException)
        {
            return false;
        }
    }

    public static void Register(PreviewPage page) => Pages[page.Token] = page;

    public static void Unregister(string token) => Pages.Remove(token);

    public static bool TryGetPage(string url, out PreviewPage page)
    {
        page = null!;
        if (!url.StartsWith(PreviewPage.PagePrefix, StringComparison.Ordinal))
            return false;
        string rest = url[PreviewPage.PagePrefix.Length..];
        int end = rest.IndexOfAny(['?', '#', '/']);
        string token = end < 0 ? rest : rest[..end];
        return Pages.TryGetValue(token, out page!);
    }

    public static void Attach(CoreWebView2 web)
    {
        web.AddWebResourceRequestedFilter(PreviewPage.Host + "*", CoreWebView2WebResourceContext.All,
            CoreWebView2WebResourceRequestSourceKinds.Document);
        web.WebResourceRequested += OnRequest;
    }

    private static void OnRequest(object? sender, CoreWebView2WebResourceRequestedEventArgs e)
    {
        var environment = ((CoreWebView2)sender!).Environment;
        string url = e.Request.Uri;
        try
        {
            if (TryGetPage(url, out var page))
            {
                e.Response = Respond(environment, Encoding.UTF8.GetBytes(page.Html), "text/html; charset=utf-8",
                    "Content-Security-Policy: " + page.ContentSecurityPolicy);
                return;
            }

            if (url.StartsWith(PreviewPage.AssetPrefix, StringComparison.Ordinal))
            {
                string relative = url[PreviewPage.AssetPrefix.Length..];
                if (Assets.TryGetValue(relative, out var type))
                {
                    string file = Path.Combine(AppContext.BaseDirectory, "Assets", relative.Replace('/', '\\'));
                    e.Response = Respond(environment, File.ReadAllBytes(file), type + "; charset=utf-8",
                        "Cache-Control: max-age=86400");
                    return;
                }
            }

            if (url.StartsWith(PreviewPage.ImagePrefix, StringComparison.Ordinal))
            {
                string[] parts = url[PreviewPage.ImagePrefix.Length..].Split('/', '?', '#');
                if (parts.Length >= 2 && Pages.TryGetValue(parts[0], out var owner) &&
                    int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int id) &&
                    owner.TryGetImage(id, out var image) &&
                    PreviewPage.TryGetImageType(image.LocalPath, out var imageType) &&
                    File.Exists(image.LocalPath))
                {
                    e.Response = Respond(environment, File.ReadAllBytes(image.LocalPath), imageType, "Cache-Control: no-store");
                    return;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            System.Diagnostics.Debug.WriteLine($"{url}: {ex.Message}");
        }

        e.Response = environment.CreateWebResourceResponse(null, 404, "Not Found", "Content-Type: text/plain");
    }

    private static CoreWebView2WebResourceResponse Respond(CoreWebView2Environment environment, byte[] content, string type, string extraHeaders)
    {
        string headers = "Content-Type: " + type + "\r\nX-Content-Type-Options: nosniff\r\n" + extraHeaders;
        return environment.CreateWebResourceResponse(new MemoryStream(content), 200, "OK", headers);
    }
}
