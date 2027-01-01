using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace MarkdownView.Services;

public enum AssociationState { NotRegistered, Registered, Default }

/// <summary>
/// Optional per-user .md file association (HKCU, no admin rights). Velopack's installer has no
/// options page, so the app offers it on first start and in Settings. Windows lets only the user
/// pick a default app once another one has been chosen, so then the Default apps page is opened.
/// </summary>
public static class FileAssociation
{
    public const string ProgId = "MarkdownView.Markdown";
    private const string AppName = "Markdown View";
    private const string ExeName = "MarkdownView.exe";
    private const string CapabilitiesKey = @"Software\MarkdownView\Capabilities";
    private const string ClassesKey = @"Software\Classes";

    // What the app was called up to version 1.0.10
    private const string OldName = "MD LightView";
    private const string OldProgId = "MDLightView.Markdown";
    private const string OldExeName = "MDLightView.exe";
    private const string OldKey = @"Software\MDLightView";

    /// <summary>The registry the association is kept in; the tests use a key of their own.</summary>
    internal static RegistryKey Root { get; set; } = Registry.CurrentUser;

    public static readonly string[] Extensions = [".md", ".markdown", ".mdown", ".mkd", ".mkdn", ".mdwn"];

    private static string ExePath => Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, ExeName);

    public static AssociationState State
    {
        get
        {
            using var command = Root.OpenSubKey($@"{ClassesKey}\{ProgId}\shell\open\command");
            if (command is null && !IsTakenOver)
                return AssociationState.NotRegistered;
            return IsDefaultFor(".md") ? AssociationState.Default : AssociationState.Registered;
        }
    }

    /// <summary>
    /// Whether the file type was registered by MD LightView and that copy is now this one, or gone. An MD LightView
    /// that is still installed on its own keeps its file type.
    /// </summary>
    private static bool IsTakenOver
    {
        get
        {
            using var command = Root.OpenSubKey($@"{ClassesKey}\{OldProgId}\shell\open\command");
            return (command?.GetValue(null) as string)?.Split('"') is [_, var exe, ..]
                && (exe.Equals(ExePath, StringComparison.OrdinalIgnoreCase) || !File.Exists(exe));
        }
    }

    /// <summary>
    /// Registers Markdown View for Markdown files and makes it the default where Windows allows it.
    /// Returns false if the user still has to confirm the default in Windows Settings.
    /// </summary>
    public static bool Register()
    {
        string exe = ExePath;
        string open = $"\"{exe}\" \"%1\"";
        var root = Root;

        WriteType(root, ProgId, exe, open);
        WriteApplication(root, ExeName, open);

        bool takenOver = IsTakenOver;
        if (takenOver)
        {
            // Windows lets no program change a default the user has chosen, so the old names stay and open this app.
            WriteType(root, OldProgId, exe, open);
            WriteApplication(root, OldExeName, open);
            RemoveOldCapabilities(root);
        }

        using (var capabilities = root.CreateSubKey(CapabilitiesKey))
        {
            capabilities.SetValue("ApplicationName", AppName);
            capabilities.SetValue("ApplicationDescription", Loc.Get("Tagline"));
            capabilities.SetValue("ApplicationIcon", $"\"{exe}\",0");
            using var associations = capabilities.CreateSubKey("FileAssociations");
            foreach (string ext in Extensions)
                associations.SetValue(ext, ProgId);
        }
        using (var registered = root.CreateSubKey(@"Software\RegisteredApplications"))
            registered.SetValue(AppName, CapabilitiesKey);

        bool allDefault = true;
        foreach (string ext in Extensions)
        {
            using var extension = root.CreateSubKey($@"{ClassesKey}\{ext}");
            using (var openWith = extension.CreateSubKey("OpenWithProgids"))
            {
                openWith.SetValue(ProgId, Array.Empty<byte>(), RegistryValueKind.None);
                if (takenOver)
                    openWith.DeleteValue(OldProgId, throwOnMissingValue: false); // the new one is offered instead
            }

            // Without a choice made by the user, the per-user default decides which app opens the file.
            // Another app's per-user default is left alone: then the user decides in Windows Settings.
            string? current = extension.GetValue(null) as string;
            if (UserChoice(ext) is null && (string.IsNullOrEmpty(current) || current == ProgId || (takenOver && current == OldProgId)))
                extension.SetValue(null, ProgId);
            allDefault &= IsDefaultFor(ext);
        }

        RefreshShell();
        return allDefault;
    }

    private static void WriteType(RegistryKey root, string progId, string exe, string open)
    {
        using var prog = root.CreateSubKey($@"{ClassesKey}\{progId}");
        prog.SetValue(null, Loc.Get("AssocTypeName"));
        prog.SetValue("FriendlyTypeName", Loc.Get("AssocTypeName"));
        using (var icon = prog.CreateSubKey("DefaultIcon"))
            icon.SetValue(null, $"\"{exe}\",0");
        using var command = prog.CreateSubKey(@"shell\open\command");
        command.SetValue(null, open);
    }

    private static void WriteApplication(RegistryKey root, string exeName, string open)
    {
        using var app = root.CreateSubKey($@"{ClassesKey}\Applications\{exeName}");
        app.SetValue("FriendlyAppName", AppName);
        using (var command = app.CreateSubKey(@"shell\open\command"))
            command.SetValue(null, open);
        if (exeName != ExeName)
        {
            app.DeleteSubKeyTree("SupportedTypes", throwOnMissingSubKey: false); // one entry in Open with is enough
            return;
        }
        using var types = app.CreateSubKey("SupportedTypes");
        foreach (string ext in Extensions)
            types.SetValue(ext, string.Empty);
    }

    private static void RemoveOldCapabilities(RegistryKey root)
    {
        root.DeleteSubKeyTree(OldKey, throwOnMissingSubKey: false);
        using var registered = root.OpenSubKey(@"Software\RegisteredApplications", writable: true);
        registered?.DeleteValue(OldName, throwOnMissingValue: false);
    }

    public static void Unregister()
    {
        var root = Root;
        try
        {
            if (IsTakenOver)
            {
                RemoveType(root, OldProgId, OldExeName);
                RemoveOldCapabilities(root);
            }
            RemoveType(root, ProgId, ExeName);
            root.DeleteSubKeyTree(@"Software\MarkdownView", throwOnMissingSubKey: false);
            using (var registered = root.OpenSubKey(@"Software\RegisteredApplications", writable: true))
                registered?.DeleteValue(AppName, throwOnMissingValue: false);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException)
        {
            Debug.WriteLine($"Unregister: {ex.Message}");
        }
        RefreshShell();
    }

    private static void RemoveType(RegistryKey root, string progId, string exeName)
    {
        foreach (string ext in Extensions)
        {
            using var extension = root.OpenSubKey($@"{ClassesKey}\{ext}", writable: true);
            if (extension is null)
                continue;
            using (var openWith = extension.OpenSubKey("OpenWithProgids", writable: true))
                openWith?.DeleteValue(progId, throwOnMissingValue: false);
            if (extension.GetValue(null) as string == progId)
                extension.DeleteValue(string.Empty, throwOnMissingValue: false);
        }
        root.DeleteSubKeyTree($@"{ClassesKey}\{progId}", throwOnMissingSubKey: false);
        root.DeleteSubKeyTree($@"{ClassesKey}\Applications\{exeName}", throwOnMissingSubKey: false);
    }

    /// <summary>An update keeps the exe path (…\current\MarkdownView.exe),
    /// so only the shell's icon cache needs a nudge. The update from MD LightView moves its file type to the new exe.</summary>
    public static void RefreshIfRegistered()
    {
        if (State != AssociationState.NotRegistered)
            Register();
        else
            RefreshShell();
    }

    /// <summary>Opens Windows' Default apps page for Markdown View, where the user can confirm the choice.</summary>
    public static void OpenDefaultAppsSettings()
    {
        try
        {
            Process.Start(new ProcessStartInfo("ms-settings:defaultapps?registeredAppUser=Markdown%20View") { UseShellExecute = true });
        }
        catch (System.ComponentModel.Win32Exception)
        {
            Process.Start(new ProcessStartInfo("ms-settings:defaultapps") { UseShellExecute = true });
        }
    }

    private static bool IsDefaultFor(string ext)
    {
        string? choice = UserChoice(ext);
        if (choice != null)
            return choice == ProgId || choice.Equals("Applications\\" + ExeName, StringComparison.OrdinalIgnoreCase)
                || (IsTakenOver && (choice == OldProgId || choice.Equals("Applications\\" + OldExeName, StringComparison.OrdinalIgnoreCase)));
        using var extension = Root.OpenSubKey($@"{ClassesKey}\{ext}");
        return extension?.GetValue(null) as string == ProgId;
    }

    private static string? UserChoice(string ext)
    {
        using var key = Root.OpenSubKey(
            $@"Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\{ext}\UserChoice");
        return key?.GetValue("ProgId") as string;
    }

    private const int ShcneAssocChanged = 0x08000000;
    private const int ShcnfIdList = 0x0000;

    [DllImport("shell32.dll")]
    private static extern void SHChangeNotify(int eventId, int flags, IntPtr item1, IntPtr item2);

    /// <summary>
    /// An update swaps the folder the shortcuts point into. If Explorer looks while the exe is gone,
    /// it caches a blank icon. This makes it read icons and associations again.
    /// </summary>
    public static void RefreshShell() => SHChangeNotify(ShcneAssocChanged, ShcnfIdList, IntPtr.Zero, IntPtr.Zero);
}
