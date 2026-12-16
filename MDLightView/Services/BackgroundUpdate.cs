using Velopack;
using Velopack.Sources;

namespace MDLightView.Services;

/// <summary>
/// Checks GitHub for a newer release when the app starts and downloads it in the background,
/// then installs it after the app has closed, so the next start runs the new version.
/// Check for updates on the About page still updates right away.
/// </summary>
internal static class BackgroundUpdate
{
    private static UpdateManager? _manager;
    private static Task<UpdateInfo?>? _download;

    public static UpdateManager CreateManager() =>
        new(new GithubSource(BuildInfo.RepoUrl, accessToken: null, prerelease: false));

    /// <summary>Starts the check and download without waiting. Call after VelopackApp.Build().Run().</summary>
    public static void Start()
    {
        var manager = CreateManager();
        if (!manager.IsInstalled)
            return; // run from Visual Studio or a build folder: nothing to update

        _manager = manager;
        _download = Task.Run(async () =>
        {
            try
            {
                var update = await manager.CheckForUpdatesAsync();
                if (update is not null)
                    await manager.DownloadUpdatesAsync(update);
                return update;
            }
            catch
            {
                return null; // offline or GitHub unreachable: try again next start
            }
        });
    }

    /// <summary>
    /// Call when the app has closed. If a download finished, hands it to Velopack's updater, which waits
    /// for this process to exit and installs it silently without restarting the app.
    /// A download that hasn't finished is dropped and starts over at the next start.
    /// With <paramref name="restart"/>, the updater starts the app again afterwards with <paramref name="restartArgs"/>.
    /// Returns true if the updater was started.
    /// </summary>
    public static bool ApplyOnExit(bool restart = false, string[]? restartArgs = null)
    {
        if (_manager is null || _download is not { IsCompletedSuccessfully: true, Result: { } update })
            return false;

        try
        {
            _manager.WaitExitThenApplyUpdates(update.TargetFullRelease, silent: true, restart: restart, restartArgs: restartArgs);
            return true;
        }
        catch
        {
            return false; // never stop the app from closing over an update
        }
    }
}
