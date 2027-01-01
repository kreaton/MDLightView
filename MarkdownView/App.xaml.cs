using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using MarkdownView.Rendering;
using MarkdownView.Services;

namespace MarkdownView;

public partial class App : Application
{
    private SingleInstance? _singleInstance;

    /// <summary>True when Windows is shutting down or the user is signing out.</summary>
    public static bool IsSessionEnding { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandledException;

        Settings.Load();
        Loc.Initialize(Settings.Current.Language);

        if (Settings.Current.SingleInstance)
        {
            _singleInstance = new SingleInstance();
            if (!_singleInstance.IsFirst && SingleInstance.TrySend(e.Args.Length > 0 ? e.Args : ["--activate"]))
            {
                Shutdown();
                return;
            }
        }

        // Only the window that stays open checks GitHub; it installs the update after closing.
        Updater.Start(BuildInfo.RepoUrl);
        ThemeService.Initialize();

        if (!PreviewServer.IsRuntimeInstalled())
        {
            if (MessageBox.Show(Loc.Get("WebViewMissing"), "Markdown View", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                Process.Start(new ProcessStartInfo("https://developer.microsoft.com/microsoft-edge/webview2/") { UseShellExecute = true });
            Shutdown(1);
            return;
        }

        var window = new MainWindow(e.Args);
        MainWindow = window;
        window.Show();

        if (_singleInstance?.IsFirst == true)
            _singleInstance.Listen(paths => Dispatcher.BeginInvoke(() => window.OpenFromOtherInstance(paths)));
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        IsSessionEnding = true;
        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _singleInstance?.Dispose();
        base.OnExit(e);
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Debug.WriteLine(e.Exception);
        MessageBox.Show(e.Exception.Message, "Markdown View", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
