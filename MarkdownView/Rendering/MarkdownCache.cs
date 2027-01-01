using System.Security.Cryptography;
using System.Text;
using MarkdownView.Services;

namespace MarkdownView.Rendering;

/// <summary>Disk cache for GitHub API renders, keyed by a SHA-256 of the Markdown text.</summary>
public sealed class MarkdownCache
{
    // Bump when the sanitizer or page format changes, so stale HTML is not reused.
    private const string KeyVersion = "gh-v1:";

    private readonly string _folder = Path.Combine(Settings.DataFolder, "Cache");

    private static TimeSpan Expiration => TimeSpan.FromDays(Math.Max(1, Settings.Current.CacheDays));
    private static long MaxBytes => (long)Math.Max(1, Settings.Current.CacheSizeMB) * 1024 * 1024;

    private string PathFor(string markdown) =>
        Path.Combine(_folder, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(KeyVersion + markdown))) + ".html");

    public bool TryGet(string markdown, out string html)
    {
        html = string.Empty;
        try
        {
            string path = PathFor(markdown);
            if (!File.Exists(path))
                return false;

            if (DateTime.UtcNow - File.GetLastWriteTimeUtc(path) > Expiration)
            {
                File.Delete(path);
                return false;
            }

            html = File.ReadAllText(path, Encoding.UTF8);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public void Set(string markdown, string html)
    {
        try
        {
            Directory.CreateDirectory(_folder);
            Trim();
            File.WriteAllText(PathFor(markdown), html, Encoding.UTF8);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Debug.WriteLine($"Cache write failed: {ex.Message}");
        }
    }

    private void Trim()
    {
        var files = Files();
        long size = files.Sum(f => f.Length);
        if (size < MaxBytes)
            return;

        long target = (long)(MaxBytes * 0.7);
        foreach (var file in files.OrderBy(f => f.LastWriteTimeUtc))
        {
            if (size <= target)
                break;
            size -= file.Length;
            file.Delete();
        }
    }

    private FileInfo[] Files() =>
        Directory.Exists(_folder) ? new DirectoryInfo(_folder).GetFiles("*.html") : [];

    public (int Count, long Bytes) Info()
    {
        try
        {
            var files = Files();
            return (files.Length, files.Sum(f => f.Length));
        }
        catch (IOException)
        {
            return (0, 0);
        }
    }

    public void Clear()
    {
        foreach (var file in Files())
        {
            try { file.Delete(); }
            catch (IOException) { }
        }
    }
}
