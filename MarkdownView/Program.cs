using MarkdownView.Services;
using Velopack;

namespace MarkdownView;

internal static class Program
{
    /// <summary>True on the first start after the installer ran: the app then offers the .md association.</summary>
    public static bool IsFirstRun { get; private set; }

    /// <summary>Tells the new process to reopen the tabs that were open, even if session restore is off.</summary>
    public const string RestoreSessionArg = "--restore-session";

    /// <summary>Tells the new process to open the Settings tab, where the restart was asked for.</summary>
    public const string OpenSettingsArg = "--open-settings";

    /// <summary>The arguments to start the app again with, or null when it just closes.</summary>
    private static string[]? _restartArgs;

    /// <summary>True while the window closes only to start again, so all its tabs must come back.</summary>
    public static bool IsRestarting => _restartArgs != null;

    /// <summary>
    /// Closes the window (which saves the session) and starts the app again once this process has shut down,
    /// with a downloaded update installed.
    /// </summary>
    public static void Restart(bool openSettings = false)
    {
        _restartArgs = openSettings ? [RestoreSessionArg, OpenSettingsArg] : [RestoreSessionArg];
        var window = System.Windows.Application.Current.MainWindow;
        window?.Close();
        if (window is { IsVisible: true })
            _restartArgs = null; // closing was cancelled to keep unsaved changes
    }

    [STAThread]
    private static void Main()
    {
        // Must be the first thing to run: handles Velopack's install/update/uninstall hooks
        // and may exit the process. Don't swallow exceptions here.
        // It installs an update that was downloaded earlier, but not while another copy is open: that would close it.
        VelopackApp.Build()
            .SetAutoApplyOnStartup(!Updater.IsAnotherCopyRunning())
            .OnAfterInstallFastCallback(_ => FileAssociation.RefreshShell())
            .OnAfterUpdateFastCallback(_ => FileAssociation.RefreshIfRegistered())
            .OnBeforeUninstallFastCallback(_ => FileAssociation.Unregister())
            .OnFirstRun(_ => IsFirstRun = true)
            .Run();

        var app = new App();
        app.InitializeComponent();
        app.Run();

        // The single-instance lock is released by now, so the new process gets its own window.
        if (Updater.InstallOnExit(_restartArgs) || _restartArgs is null)
            return; // the installer restarts the app itself after installing
        if (Environment.ProcessPath is string exe)
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe, _restartArgs) { UseShellExecute = false });
    }
}
