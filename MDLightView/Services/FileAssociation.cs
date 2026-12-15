using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace MDLightView.Services;

public enum AssociationState { NotRegistered, Registered, Default }

/// <summary>
/// Optional per-user .md file association (HKCU, no admin rights). Velopack's installer has no
/// options page, so the app offers it on first start and in Settings. Windows lets only the user
/// pick a default app once another one has been chosen, so then the Default apps page is opened.
/// </summary>
public static class FileAssociation
{
    public const string ProgId = "MDLightView.Markdown";
    private const string AppName = "MD LightView";
    private const string ExeName = "MDLightView.exe";
    private const string CapabilitiesKey = @"Software\MDLightView\Capabilities";
    private const string ClassesKey = @"Software\Classes";

    public static readonly string[] Extensions = [".md", ".markdown", ".mdown", ".mkd", ".mkdn", ".mdwn"];

    private static string ExePath => Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, ExeName);

    public static AssociationState State
    {
        get
        {
            using var command = Registry.CurrentUser.OpenSubKey($@"{ClassesKey}\{ProgId}\shell\open\command");
            if (command is null)
                return AssociationState.NotRegistered;
            return IsDefaultFor(".md") ? AssociationState.Default : AssociationState.Registered;
        }
    }

    /// <summary>
    /// Registers MD LightView for Markdown files and makes it the default where Windows allows it.
    /// Returns false if the user still has to confirm the default in Windows Settings.
    /// </summary>
    public static bool Register()
    {
        string exe = ExePath;
        string open = $"\"{exe}\" \"%1\"";
        var root = Registry.CurrentUser;

        using (var prog = root.CreateSubKey($@"{ClassesKey}\{ProgId}"))
        {
            prog.SetValue(null, Loc.Get("AssocTypeName"));
            prog.SetValue("FriendlyTypeName", Loc.Get("AssocTypeName"));
            using (var icon = prog.CreateSubKey("DefaultIcon"))
                icon.SetValue(null, $"\"{exe}\",0");
            using (var command = prog.CreateSubKey(@"shell\open\command"))
                command.SetValue(null, open);
        }

        using (var app = root.CreateSubKey($@"{ClassesKey}\Applications\{ExeName}"))
        {
            app.SetValue("FriendlyAppName", AppName);
            using (var command = app.CreateSubKey(@"shell\open\command"))
                command.SetValue(null, open);
            using var types = app.CreateSubKey("SupportedTypes");
            foreach (string ext in Extensions)
                types.SetValue(ext, string.Empty);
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
                openWith.SetValue(ProgId, Array.Empty<byte>(), RegistryValueKind.None);

            // Without a choice made by the user, the per-user default decides which app opens the file.
            // Another app's per-user default is left alone: then the user decides in Windows Settings.
            string? current = extension.GetValue(null) as string;
            if (UserChoice(ext) is null && (string.IsNullOrEmpty(current) || current == ProgId))
                extension.SetValue(null, ProgId);
            allDefault &= IsDefaultFor(ext);
        }

        RefreshShell();
        return allDefault;
    }

    public static void Unregister()
    {
        var root = Registry.CurrentUser;
        try
        {
            foreach (string ext in Extensions)
            {
                using var extension = root.OpenSubKey($@"{ClassesKey}\{ext}", writable: true);
                if (extension is null)
                    continue;
                using (var openWith = extension.OpenSubKey("OpenWithProgids", writable: true))
                    openWith?.DeleteValue(ProgId, throwOnMissingValue: false);
                if (extension.GetValue(null) as string == ProgId)
                    extension.DeleteValue(string.Empty, throwOnMissingValue: false);
            }

            root.DeleteSubKeyTree($@"{ClassesKey}\{ProgId}", throwOnMissingSubKey: false);
            root.DeleteSubKeyTree($@"{ClassesKey}\Applications\{ExeName}", throwOnMissingSubKey: false);
            root.DeleteSubKeyTree(@"Software\MDLightView", throwOnMissingSubKey: false);
            using (var registered = root.OpenSubKey(@"Software\RegisteredApplications", writable: true))
                registered?.DeleteValue(AppName, throwOnMissingValue: false);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException)
        {
            Debug.WriteLine($"Unregister: {ex.Message}");
        }
        RefreshShell();
    }

    /// <summary>An update keeps the exe path (…\current\MDLightView.exe); only the shell's icon cache needs a nudge.</summary>
    public static void RefreshIfRegistered()
    {
        if (State != AssociationState.NotRegistered)
            Register();
        else
            RefreshShell();
    }

    /// <summary>Opens Windows' Default apps page for MD LightView, where the user can confirm the choice.</summary>
    public static void OpenDefaultAppsSettings()
    {
        try
        {
            Process.Start(new ProcessStartInfo("ms-settings:defaultapps?registeredAppUser=MD%20LightView") { UseShellExecute = true });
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
            return choice == ProgId || choice.Equals("Applications\\" + ExeName, StringComparison.OrdinalIgnoreCase);
        using var extension = Registry.CurrentUser.OpenSubKey($@"{ClassesKey}\{ext}");
        return extension?.GetValue(null) as string == ProgId;
    }

    private static string? UserChoice(string ext)
    {
        using var key = Registry.CurrentUser.OpenSubKey(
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
