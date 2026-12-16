using MDLightView.Services;
using Velopack;

namespace MDLightView;

internal static class Program
{
    /// <summary>True on the first start after the installer ran: the app then offers the .md association.</summary>
    public static bool IsFirstRun { get; private set; }

    /// <summary>Tells the new process to reopen the tabs that were open, even if session restore is off.</summary>
    public const string RestoreSessionArg = "--restore-session";

    /// <summary>Tells the new process to open the Settings tab, where the restart was asked for.</summary>
    public const string OpenSettingsArg = "--open-settings";

    private static bool _restartRequested;

    /// <summary>Closes the window (which saves the session) and starts the app again once this process has shut down.</summary>
    public static void Restart()
    {
        _restartRequested = true;
        var window = System.Windows.Application.Current.MainWindow;
        window?.Close();
        if (window is { IsVisible: true })
            _restartRequested = false; // closing was cancelled to keep unsaved changes

    }

    [STAThread]
    private static void Main()
    {
        // Must be the first thing to run: handles Velopack's install/update/uninstall hooks
        // and may exit the process. Don't swallow exceptions here.
        VelopackApp.Build()
            .OnAfterInstallFastCallback(_ => FileAssociation.RefreshShell())
            .OnAfterUpdateFastCallback(_ => FileAssociation.RefreshIfRegistered())
            .OnBeforeUninstallFastCallback(_ => FileAssociation.Unregister())
            .OnFirstRun(_ => IsFirstRun = true)
            .Run();

        var app = new App();
        app.InitializeComponent();
        app.Run();

        // The single-instance lock is released by now, so the new process gets its own window.
        string[] restartArgs = [RestoreSessionArg, OpenSettingsArg];
        if (BackgroundUpdate.ApplyOnExit(_restartRequested, restartArgs) || !_restartRequested)
            return; // the updater restarts the app itself after installing
        if (Environment.ProcessPath is string exe)
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe, restartArgs) { UseShellExecute = false });
    }
}
