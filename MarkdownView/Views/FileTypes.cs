using System.Diagnostics;

namespace MarkdownView.Views;

/// <summary>What to do with a file a document links to.</summary>
internal static class FileTypes
{
    private static readonly HashSet<string> Markdown = new(StringComparer.OrdinalIgnoreCase)
    {
        ".md", ".markdown", ".mdown", ".mkd", ".mkdn", ".mdwn", ".mdx", ".mkdown"
    };

    // Plain text that Windows might otherwise run (e.g. .js, .ps1): always open in Notepad.
    private static readonly HashSet<string> Text = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".log", ".js", ".mjs", ".cjs", ".ts", ".json", ".csv", ".xml", ".yaml", ".yml", ".toml",
        ".ini", ".cfg", ".conf", ".ps1", ".psm1", ".bat", ".cmd", ".sh", ".py", ".cs", ".css", ".html", ".htm",
        ".sql", ".vb", ".vbs", ".reg", ".gitignore", ".editorconfig"
    };

    // Documents and media that are safe to hand to their default app.
    private static readonly HashSet<string> Viewable = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", ".avif", ".svg", ".ico", ".tif", ".tiff",
        ".mp4", ".mp3", ".wav", ".docx", ".xlsx", ".pptx", ".odt"
    };

    public static bool IsMarkdown(string path) => Markdown.Contains(Path.GetExtension(path));

    /// <summary>Opens a linked file that is not Markdown, without ever running a program.</summary>
    public static void OpenOther(string path)
    {
        if (Directory.Exists(path))
        {
            Process.Start(new ProcessStartInfo("explorer.exe", Quote(path)) { UseShellExecute = false });
            return;
        }

        string ext = Path.GetExtension(path);
        if (Text.Contains(ext))
            Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "notepad.exe"), Quote(path)) { UseShellExecute = false });
        else if (Viewable.Contains(ext))
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        else
            RevealInExplorer(path);
    }

    public static void RevealInExplorer(string path) =>
        Process.Start(new ProcessStartInfo(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"),
            "/select," + Quote(path)) { UseShellExecute = false });

    public static void OpenExternal(Uri uri)
    {
        if (uri.Scheme is "http" or "https" or "mailto")
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
    }

    private static string Quote(string path) => "\"" + path.Replace("\"", string.Empty) + "\"";
}
