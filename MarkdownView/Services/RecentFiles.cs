namespace MarkdownView.Services;

/// <summary>Most-recently-opened documents, kept in the settings file.</summary>
public static class RecentFiles
{
    public static event Action? Changed;

    public static IReadOnlyList<string> Items => Settings.Current.RecentFiles;

    public static void Add(string path)
    {
        string full = Path.GetFullPath(path);
        var list = Settings.Current.RecentFiles;
        list.RemoveAll(p => string.Equals(p, full, StringComparison.OrdinalIgnoreCase));
        list.Insert(0, full);
        Trim();
        Settings.Save();
        Changed?.Invoke();
    }

    public static void Remove(string path)
    {
        if (Settings.Current.RecentFiles.RemoveAll(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase)) > 0)
        {
            Settings.Save();
            Changed?.Invoke();
        }
    }

    public static void Clear()
    {
        Settings.Current.RecentFiles.Clear();
        Settings.Save();
        Changed?.Invoke();
    }

    public static void Trim()
    {
        var list = Settings.Current.RecentFiles;
        int max = Math.Max(1, Settings.Current.MaxRecentFiles);
        if (list.Count > max)
            list.RemoveRange(max, list.Count - max);
    }

    /// <summary>
    /// The folder part to show next to a file name: just the parent folder, or as many
    /// parent folders as it takes to tell apart recent files with the same name.
    /// </summary>
    public static string DisplayFolder(string path)
    {
        string? directory = Path.GetDirectoryName(path);
        if (string.IsNullOrEmpty(directory))
            return path;

        string name = Path.GetFileName(path);
        var others = Items
            .Where(p => !string.Equals(p, path, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(Path.GetFileName(p), name, StringComparison.OrdinalIgnoreCase))
            .Select(p => Path.GetDirectoryName(p) ?? string.Empty)
            .ToArray();

        string folder = Path.GetFileName(directory);
        if (string.IsNullOrEmpty(folder))
            return directory;

        string? parent = Path.GetDirectoryName(directory);
        while (others.Any(o => o.EndsWith(Path.DirectorySeparatorChar + folder, StringComparison.OrdinalIgnoreCase)))
        {
            string parentName = Path.GetFileName(parent ?? string.Empty);
            if (string.IsNullOrEmpty(parentName))
                return directory;
            folder = Path.Combine(parentName, folder);
            parent = Path.GetDirectoryName(parent);
        }

        return folder;
    }
}
