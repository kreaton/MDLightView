using MDLightView.Services;
using Velopack;

namespace MDLightView;

internal static class Program
{
    /// <summary>True on the first start after the installer ran: the app then offers the .md association.</summary>
    public static bool IsFirstRun { get; private set; }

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

        BackgroundUpdate.ApplyOnExit();
    }
}
