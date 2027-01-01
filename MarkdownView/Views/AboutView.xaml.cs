using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Navigation;
using MarkdownView.Services;

namespace MarkdownView.Views;

/// <summary>About tab: version, credit to Nicola Carpanese's MDViewer, components and shortcuts.</summary>
public partial class AboutView : UserControl
{
    private static readonly (string Name, string License, string Url)[] ComponentList =
    [
        ("MDViewer — Nicola Carpanese", "MIT", "https://github.com/n-car/MDViewer"),
        ("Markdig", "BSD-2-Clause", "https://github.com/xoofx/markdig"),
        ("Html Agility Pack", "MIT", "https://github.com/zzzprojects/html-agility-pack"),
        ("Mermaid 12.4.1", "MIT", "https://github.com/mermaid-js/mermaid"),
        ("highlight.js 11.12.0", "BSD-3-Clause", "https://github.com/highlightjs/highlight.js"),
        ("Microsoft Edge WebView2", "Microsoft", "https://developer.microsoft.com/microsoft-edge/webview2/"),
        ("Velopack", "MIT", "https://github.com/velopack/velopack")
    ];

    public AboutView()
    {
        InitializeComponent();

        VersionText.Text = BuildInfo.Display + " · .NET " + Environment.Version.ToString(2) + " · " + BuildInfo.Copyright;

        foreach (var (name, license, url) in ComponentList)
        {
            var link = new Hyperlink(new Run(name)) { NavigateUri = new Uri(url) };
            link.RequestNavigate += Link_RequestNavigate;
            var line = new TextBlock { Margin = new Thickness(0, 3, 0, 3) };
            line.Inlines.Add(link);
            var licenseRun = new Run("  ·  " + license);
            licenseRun.SetResourceReference(TextElement.ForegroundProperty, "AppMutedTextBrush");
            line.Inlines.Add(licenseRun);
            Components.Items.Add(line);
        }

        (string Keys, string Key)[] shortcuts =
        [
            ("Ctrl+O", "ScOpen"), ("Ctrl+W", "ScClose"), ("Ctrl+Shift+W", "ScCloseMany"), ("Ctrl+Shift+T", "ScReopen"),
            ("Ctrl+Tab / Ctrl+Shift+Tab", "ScSwitch"), ("Ctrl+1 … Ctrl+9", "ScGoTo"), ("Ctrl+V", "ScPaste"), ("Ctrl+S / Ctrl+Shift+S", "ScSave"), ("Ctrl+Shift+E", "ScEditor"),
            ("F5", "ScReload"), ("F4", "ScEdit"),
            ("Ctrl+P", "ScPrint"), ("Ctrl+E", "ScPdf"), ("Alt+← / Alt+→", "ScBackForward"),
            ("Ctrl+F", "ScFind"), ("Ctrl++ / Ctrl+− / Ctrl+0", "ScZoom"), ("Ctrl+,", "ScSettings")
        ];
        for (int i = 0; i < shortcuts.Length; i++)
        {
            ShortcutGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var keys = new TextBlock
            {
                Text = shortcuts[i].Keys,
                FontFamily = new System.Windows.Media.FontFamily("Cascadia Mono, Consolas"),
                Margin = new Thickness(0, 3, 12, 3)
            };
            var what = new TextBlock { Text = Loc.Get(shortcuts[i].Key), Margin = new Thickness(0, 3, 0, 3) };
            Grid.SetRow(keys, i);
            Grid.SetRow(what, i);
            Grid.SetColumn(what, 1);
            ShortcutGrid.Children.Add(keys);
            ShortcutGrid.Children.Add(what);
        }
    }

    private void Coffee_Click(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo(BuildInfo.BuyMeACoffeeUrl) { UseShellExecute = true });

    private async void CheckForUpdates_Click(object sender, RoutedEventArgs e)
    {
        // The tab can be closed while this is waiting for GitHub, so it holds on to the window.
        var owner = Window.GetWindow(this);
        string title = Loc.Get("CheckUpdates");
        if (!Updater.IsAvailable)
        {
            MessageBox.Show(owner, Loc.Get("UpdateDevBuild"), title);
            return;
        }

        UpdateButton.IsEnabled = false;
        try
        {
            if (await Updater.DownloadLatestAsync() is not { } update)
            {
                MessageBox.Show(owner, Loc.Get("UpdateLatest"), title);
                return;
            }
            if (Updater.IsAnotherCopyRunning())
            {
                MessageBox.Show(owner, Loc.Format("UpdateOtherCopies", update.Version), title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (MessageBox.Show(owner, Loc.Format("UpdateAvailable", update.Version), title,
                    MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                Program.Restart();
        }
        catch (Exception ex)
        {
            MessageBox.Show(owner, Loc.Format("UpdateFailed", ex.Message), title, MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            UpdateButton.IsEnabled = true;
        }
    }

    private void Link_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        if (e.Uri.Scheme is "https" or "http")
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        e.Handled = true;
    }
}
