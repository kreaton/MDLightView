using System.ComponentModel;
using System.Diagnostics;

namespace MarkdownView.Services;

/// <summary>Opens a document in the external editor chosen in Settings (Notepad by default).</summary>
public static class ExternalEditor
{
    /// <summary>Starts the editor. Throws <see cref="Win32Exception"/> when the program can't be started.</summary>
    public static void Open(string file)
    {
        var settings = Settings.Current;
        string program = Environment.ExpandEnvironmentVariables(settings.EditorPath.Trim().Trim('"'));
        if (program.Length == 0)
            program = AppSettings.DefaultEditor;

        string template = settings.EditorArguments ?? string.Empty;
        string arguments = template.Contains("{file}", StringComparison.OrdinalIgnoreCase)
            ? template.Replace("{file}", file, StringComparison.OrdinalIgnoreCase)
            : (template + " \"" + file + "\"").Trim();

        // Shell execute finds programs on PATH and in App Paths (notepad++.exe, for example).
        Process.Start(new ProcessStartInfo(program, arguments)
        {
            UseShellExecute = true,
            WorkingDirectory = Path.GetDirectoryName(file) ?? string.Empty
        });
    }
}
