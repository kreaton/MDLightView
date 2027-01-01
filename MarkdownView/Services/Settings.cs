using System.Text.Json;
using System.Text.Json.Serialization;

namespace MarkdownView.Services;

public enum ThemePreference { System, Light, Dark }

// Stored by name in settings.json: add new languages anywhere, but never rename one.
public enum LanguagePreference { Auto, English, Italian, Danish, German, French, Dutch, Spanish, Swedish, Norwegian, Polish }

public enum RendererKind { Markdig, GitHub }

/// <summary>Which part of the app a settings change affects.</summary>
public enum SettingsArea { Theme, Language, Rendering, AutoReload, RecentFiles, Cache, Other }

public sealed class WindowPlacement
{
    public double Left { get; set; }
    public double Top { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
    public bool Maximized { get; set; }
}

/// <summary>User settings, stored as JSON in %LOCALAPPDATA%\MarkdownView\settings.json.</summary>
public sealed class AppSettings
{
    public ThemePreference Theme { get; set; } = ThemePreference.System;
    public LanguagePreference Language { get; set; } = LanguagePreference.Auto;

    public RendererKind Renderer { get; set; } = RendererKind.Markdig;
    public bool HardLineBreaks { get; set; } = true;
    public bool SyntaxHighlighting { get; set; } = true;
    public bool MermaidDiagrams { get; set; } = true;
    public bool RemoteImages { get; set; } = true;

    public bool AutoReload { get; set; } = true;
    public bool LinksInNewTab { get; set; } = true;
    public bool SingleInstance { get; set; } = true;
    public bool RestoreSession { get; set; } = true;
    public bool RememberWindow { get; set; } = true;

    public int MaxRecentFiles { get; set; } = 15;
    public int CacheDays { get; set; } = 7;
    public int CacheSizeMB { get; set; } = 50;
    public double PdfMarginMm { get; set; } = 10;

    public const string DefaultEditor = "notepad.exe";
    public const string DefaultEditorArguments = "\"{file}\"";
    public string EditorPath { get; set; } = DefaultEditor;
    public string EditorArguments { get; set; } = DefaultEditorArguments;

    public WindowPlacement? Window { get; set; }
    public List<string> Session { get; set; } = [];
    public int SessionActiveIndex { get; set; }
    public List<string> RecentFiles { get; set; } = [];
}

public static class Settings
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string DataFolder { get; } = Folder("MarkdownView");

    /// <summary>Where the settings were when the app was called MD LightView; read until the first save.</summary>
    private static string OldFilePath => Path.Combine(Folder("MDLightView"), "settings.json");

    private static string Folder(string name) =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), name);

    private static string FilePath => Path.Combine(DataFolder, "settings.json");

    public static AppSettings Current { get; private set; } = new();

    /// <summary>Raised on the UI thread after a change made through <see cref="Update"/>.</summary>
    public static event Action<SettingsArea>? Changed;

    public static void Load()
    {
        try
        {
            string path = File.Exists(FilePath) ? FilePath : OldFilePath;
            if (File.Exists(path))
                Current = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), JsonOptions) ?? new();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            System.Diagnostics.Debug.WriteLine($"Settings could not be read: {ex.Message}");
            Current = new();
        }

        Current.MaxRecentFiles = Math.Clamp(Current.MaxRecentFiles, 1, 50);
        Current.CacheDays = Math.Clamp(Current.CacheDays, 1, 365);
        Current.CacheSizeMB = Math.Clamp(Current.CacheSizeMB, 1, 2000);
        Current.PdfMarginMm = Math.Clamp(Current.PdfMarginMm, 0, 50);
        if (string.IsNullOrWhiteSpace(Current.EditorPath))
            Current.EditorPath = AppSettings.DefaultEditor;
        Current.EditorArguments ??= AppSettings.DefaultEditorArguments;
    }

    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(DataFolder);
            string temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(Current, JsonOptions));
            File.Move(temp, FilePath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Debug.WriteLine($"Settings could not be saved: {ex.Message}");
        }
    }

    public static void Update(Action<AppSettings> change, SettingsArea area)
    {
        change(Current);
        Save();
        Changed?.Invoke(area);
    }

    public static void ResetToDefaults()
    {
        var fresh = new AppSettings
        {
            Window = Current.Window,
            Session = Current.Session,
            SessionActiveIndex = Current.SessionActiveIndex,
            RecentFiles = Current.RecentFiles
        };
        Current = fresh;
        Save();
        foreach (var area in Enum.GetValues<SettingsArea>())
            Changed?.Invoke(area);
    }
}
