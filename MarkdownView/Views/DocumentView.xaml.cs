using System.Globalization;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using MarkdownView.Rendering;
using MarkdownView.Services;
using Microsoft.Web.WebView2.Core;

namespace MarkdownView.Views;

/// <summary>One document tab: a WebView2 preview with its own history and file watcher.</summary>
public partial class DocumentView : UserControl
{
    private const int MaxPages = 40;

    private readonly LinkedList<PreviewPage> _pages = new();
    private readonly DispatcherTimer _reloadTimer;
    private FileSystemWatcher? _watcher;
    private string? _watchedPath;
    private Task? _initialization;
    private int _renderSequence;
    private bool _closed;

    // Text shown instead of the file on disk: unsaved edits, or a pasted document that has no file yet.
    private string? _buffer;
    private string? _bufferPath;
    // The file's text as last read or saved, to tell whether the buffer differs from it.
    private string? _diskText;
    private bool _diskHasBom;
    private bool _changedOnDisk;
    private bool _syncingEditor;
    private readonly DispatcherTimer _liveTimer;

    public DocumentView()
    {
        InitializeComponent();
        Web.DefaultBackgroundColor = ThemeService.IsDark
            ? System.Drawing.Color.FromArgb(27, 29, 33)
            : System.Drawing.Color.White;

        // Waits for the editor to finish saving: every change restarts the timer.
        _reloadTimer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher) { Interval = TimeSpan.FromMilliseconds(350) };
        _reloadTimer.Tick += async (_, _) =>
        {
            _reloadTimer.Stop();
            await ReloadFromDiskAsync();
        };

        // Live preview: re-render a moment after typing stops.
        _liveTimer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher) { Interval = TimeSpan.FromMilliseconds(400) };
        _liveTimer.Tick += async (_, _) =>
        {
            _liveTimer.Stop();
            await ReloadAsync();
        };
    }

    public string? CurrentPath { get; private set; }
    public string Title => CurrentPath is null ? Loc.Get("Loading") : (IsDirty ? "• " : "") + Path.GetFileName(CurrentPath);

    /// <summary>A pasted document that has not been saved to a file yet.</summary>
    public bool IsUntitled { get; private set; }

    /// <summary>The text differs from the file, or there is no file yet.</summary>
    public bool IsDirty => IsUntitled || (_buffer != null && _bufferPath == CurrentPath &&
                                          Normalize(_buffer) != Normalize(_diskText ?? string.Empty));

    public bool IsEditorOpen => EditorPanel.Visibility == Visibility.Visible;
    public string? StatusText { get; private set; }
    public bool StatusIsError { get; private set; }
    public bool IsBusy { get; private set; }
    // History would show other files; unsaved text would be lost, so it waits until it is saved.
    public bool CanGoBack => !IsDirty && Web.CoreWebView2?.CanGoBack == true;
    public bool CanGoForward => !IsDirty && Web.CoreWebView2?.CanGoForward == true;
    public bool HasDocument => CurrentPath != null && Web.CoreWebView2 != null;

    /// <summary>Title, path, history, busy state or status changed.</summary>
    public event Action<DocumentView>? StateChanged;

    /// <summary>A link or a file dropped on the preview asks for a new tab.</summary>
    public event Action<string, string?>? OpenInNewTabRequested;

    private Task EnsureWebViewAsync() => _initialization ??= InitializeWebViewAsync();

    private async Task InitializeWebViewAsync()
    {
        try
        {
            var environment = await PreviewServer.GetEnvironmentAsync();
            await Web.EnsureCoreWebView2Async(environment);
        }
        catch
        {
            _initialization = null;
            throw;
        }

        var core = Web.CoreWebView2;
        var settings = core.Settings;
        settings.IsStatusBarEnabled = false;
        settings.IsGeneralAutofillEnabled = false;
        settings.IsPasswordAutosaveEnabled = false;
        settings.AreHostObjectsAllowed = false;
        settings.IsWebMessageEnabled = true;
#if !DEBUG
        settings.AreDevToolsEnabled = false;
#endif
        PreviewServer.Attach(core);
        core.NavigationStarting += OnNavigationStarting;
        core.NewWindowRequested += OnNewWindowRequested;
        core.WebMessageReceived += OnWebMessageReceived;
        core.HistoryChanged += (_, _) => RaiseStateChanged();
        core.SourceChanged += (_, _) => SyncWithShownPage();
    }

    public Task OpenAsync(string path, string? fragment = null)
    {
        string full = Path.GetFullPath(path);
        // A background tab's WebView2 starts only when the tab is first shown, so record the
        // file now: the tab title, duplicate check and saved session depend on it.
        if (CurrentPath is null)
            SetCurrentPath(full);
        return RenderAsync(full, fragment, keepScroll: false, replace: false);
    }

    /// <summary>Shows text that has no file yet. <paramref name="path"/> is where Save suggests to put it.</summary>
    public Task OpenUntitledAsync(string text, string path)
    {
        IsUntitled = true;
        _buffer = text;
        _bufferPath = path;
        SetCurrentPath(path);
        return RenderAsync(path, null, keepScroll: false, replace: false);
    }

    public Task ReloadAsync() =>
        CurrentPath is null ? Task.CompletedTask : RenderAsync(CurrentPath, null, keepScroll: true, replace: true);

    /// <summary>The file changed on disk. Unsaved edits win, with a warning; otherwise the new file is shown.</summary>
    private Task ReloadFromDiskAsync()
    {
        if (IsDirty)
        {
            _changedOnDisk = true;
            SetStatus(Loc.Get("ChangedOnDisk"), true);
            return Task.CompletedTask;
        }
        _buffer = null;
        return ReloadAsync();
    }

    private async Task RenderAsync(string path, string? fragment, bool keepScroll, bool replace)
    {
        if (_closed)
            return;

        int sequence = ++_renderSequence;
        SetBusy(true);
        try
        {
            await EnsureWebViewAsync();
            if (CurrentPath is null)
                SetCurrentPath(path);

            string markdown;
            try
            {
                if (_buffer != null && _bufferPath == path)
                {
                    markdown = _buffer;
                }
                else
                {
                    (markdown, _diskHasBom) = await ReadTextAsync(path);
                    _diskText = markdown;
                    _buffer = null;
                    _changedOnDisk = false;
                    ShowInEditor(markdown); // keeps an open editor in step with the file
                }
            }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
            {
                SetStatus(Loc.Format("FileNotFound", path), true);
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                SetStatus(Loc.Format("FileReadError", Path.GetFileName(path), ex.Message), true);
                return;
            }

            var result = await MarkdownRenderer.RenderAsync(markdown, Settings.Current.Renderer);
            if (sequence != _renderSequence || _closed)
                return;

            var page = PreviewPage.Build(path, result, ThemeService.IsDark);
            Remember(page);

            var core = Web.CoreWebView2;
            bool showingOwnPage = PreviewServer.TryGetPage(core.Source, out var shown) && _pages.Contains(shown);
            string url = page.Url;
            if (keepScroll && showingOwnPage)
            {
                int y = await GetScrollPositionAsync();
                if (sequence != _renderSequence || _closed)
                    return;
                if (y > 0)
                    url += "?y=" + y.ToString(CultureInfo.InvariantCulture);
            }
            if (!string.IsNullOrEmpty(fragment))
                url += fragment.StartsWith('#') ? fragment : "#" + fragment;

            if (replace && showingOwnPage)
                await core.ExecuteScriptAsync("location.replace(" + JsonSerializer.Serialize(url) + ")");
            else
                core.Navigate(url);

            SetCurrentPath(path);
            if (_changedOnDisk)
                SetStatus(Loc.Get("ChangedOnDisk"), true);
            else
                SetStatus(result.Success ? (result.FromCache ? Loc.Get("FromCache") : null) : result.Error, !result.Success);
            if (!replace && !IsUntitled)
                RecentFiles.Add(path);
        }
        catch (WebView2RuntimeNotFoundException)
        {
            SetStatus(Loc.Format("WebViewFailed", "WebView2 Runtime"), true);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            SetStatus(Loc.Format("WebViewFailed", ex.Message), true);
        }
        finally
        {
            if (sequence == _renderSequence)
                SetBusy(false);
        }
    }

    /// <summary>Reads the file, retrying briefly while an editor still holds it locked.</summary>
    private static async Task<(string Text, bool HasBom)> ReadTextAsync(string path)
    {
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete, 4096, useAsync: true);
                var start = new byte[3];
                int read = await stream.ReadAsync(start);
                bool bom = read == 3 && start[0] == 0xEF && start[1] == 0xBB && start[2] == 0xBF;
                stream.Position = 0;
                using var reader = new StreamReader(stream, detectEncodingFromByteOrderMarks: true);
                return (await reader.ReadToEndAsync(), bom);
            }
            catch (IOException) when (attempt < 4 && File.Exists(path))
            {
                await Task.Delay(120);
            }
        }
    }

    private async Task<int> GetScrollPositionAsync()
    {
        try
        {
            string value = await Web.CoreWebView2.ExecuteScriptAsync("Math.round(window.scrollY)");
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int y) ? y : 0;
        }
        catch (InvalidOperationException)
        {
            return 0;
        }
    }

    private void Remember(PreviewPage page)
    {
        PreviewServer.Register(page);
        _pages.AddLast(page);
        while (_pages.Count > MaxPages)
        {
            PreviewServer.Unregister(_pages.First!.Value.Token);
            _pages.RemoveFirst();
        }
    }

    /// <summary>After Back/Forward the shown page may belong to another document.</summary>
    private void SyncWithShownPage()
    {
        var core = Web.CoreWebView2;
        if (core != null && PreviewServer.TryGetPage(core.Source, out var page) && _pages.Contains(page) &&
            !string.Equals(page.DocumentPath, CurrentPath, StringComparison.OrdinalIgnoreCase))
        {
            SetCurrentPath(page.DocumentPath);
            SetStatus(null, false);
            _diskText = null;
            if (IsEditorOpen)
                _ = LoadEditorFromDiskAsync();
        }
        RaiseStateChanged();
    }

    private void SetCurrentPath(string path)
    {
        CurrentPath = path;
        Watch(path);
        RaiseStateChanged();
    }

    private void OnNavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        if (e.Uri.StartsWith(PreviewPage.Host, StringComparison.Ordinal))
            return;

        // Nothing but the app's own pages is shown in the preview.
        e.Cancel = true;
        if (Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri))
            Dispatcher.BeginInvoke(() => HandleOutsideNavigation(uri));
    }

    private void OnNewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        e.Handled = true;
        if (Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri))
            Dispatcher.BeginInvoke(() => HandleOutsideNavigation(uri));
    }

    /// <summary>A web link, or a file dropped onto the preview.</summary>
    private void HandleOutsideNavigation(Uri uri)
    {
        try
        {
            if (uri.IsFile)
            {
                if (FileTypes.IsMarkdown(uri.LocalPath))
                    OpenInNewTabRequested?.Invoke(uri.LocalPath, null);
                else if (File.Exists(uri.LocalPath) || Directory.Exists(uri.LocalPath))
                    FileTypes.OpenOther(uri.LocalPath);
            }
            else
            {
                FileTypes.OpenExternal(uri);
            }
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            SetStatus(Loc.Format("OpenFailed", uri.ToString(), ex.Message), true);
        }
    }

    private async void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!PreviewServer.TryGetPage(e.Source, out var page) || !_pages.Contains(page))
            return;

        string? type;
        JsonElement root;
        try
        {
            using (var json = JsonDocument.Parse(e.WebMessageAsJson))
                root = json.RootElement.Clone();
            if (root.ValueKind != JsonValueKind.Object)
                return;
            type = root.TryGetProperty("type", out var t) ? t.GetString() : null;
        }
        catch (JsonException)
        {
            return;
        }

        if (type == "ready")
        {
            SyncWithShownPage();
        }
        else if (type == "link" && root.TryGetProperty("id", out var id) && id.TryGetInt32(out int linkId) &&
                 page.TryGetLink(linkId, out var target))
        {
            bool newTab = root.TryGetProperty("newTab", out var n) && n.ValueKind == JsonValueKind.True;
            await OpenLinkAsync(target, newTab);
        }
    }

    private async Task OpenLinkAsync(Uri target, bool newTab)
    {
        string path = target.LocalPath;
        string? fragment = string.IsNullOrEmpty(target.Fragment) ? null : target.Fragment;
        try
        {
            if (!File.Exists(path) && !Directory.Exists(path))
            {
                SetStatus(Loc.Format("FileNotFound", path), true);
                return;
            }

            if (!FileTypes.IsMarkdown(path) || Directory.Exists(path))
            {
                FileTypes.OpenOther(path);
                return;
            }

            if (newTab || Settings.Current.LinksInNewTab || IsDirty)
                OpenInNewTabRequested?.Invoke(path, fragment);
            else if (fragment != null && string.Equals(path, CurrentPath, StringComparison.OrdinalIgnoreCase))
                await Web.CoreWebView2.ExecuteScriptAsync("location.hash = " + JsonSerializer.Serialize(fragment));
            else
                await RenderAsync(path, fragment, keepScroll: false, replace: false);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            SetStatus(Loc.Format("OpenFailed", Path.GetFileName(path), ex.Message), true);
        }
    }

    public void GoBack()
    {
        if (CanGoBack)
            Web.CoreWebView2.GoBack();
    }

    public void GoForward()
    {
        if (CanGoForward)
            Web.CoreWebView2.GoForward();
    }

    public async Task PrintAsync()
    {
        await PrepareForPrintAsync();
        Web.CoreWebView2.ShowPrintUI(CoreWebView2PrintDialogKind.Browser);
    }

    public async Task<bool> ExportPdfAsync(string file)
    {
        await PrepareForPrintAsync();
        var core = Web.CoreWebView2;
        var print = core.Environment.CreatePrintSettings();
        double margin = Settings.Current.PdfMarginMm / 25.4;
        print.MarginTop = print.MarginBottom = print.MarginLeft = print.MarginRight = margin;
        print.ScaleFactor = 1.0;
        print.ShouldPrintBackgrounds = true;
        print.ShouldPrintHeaderAndFooter = false;
        return await core.PrintToPdfAsync(file, print);
    }

    /// <summary>Gives dark previews light diagrams before printing.</summary>
    private Task PrepareForPrintAsync() =>
        Web.CoreWebView2.CallDevToolsProtocolMethodAsync("Runtime.evaluate",
            "{\"expression\":\"window.mdlPreparePrint?.()\",\"awaitPromise\":true}");

    public void FocusPreview() => Web.Focus();

    /// <summary>Settings changed: re-render, or start or stop watching the file.</summary>
    public async Task ApplySettingsAsync(SettingsArea area)
    {
        switch (area)
        {
            case SettingsArea.AutoReload:
                if (CurrentPath != null)
                    Watch(CurrentPath);
                break;
            case SettingsArea.Theme:
                Web.DefaultBackgroundColor = ThemeService.IsDark
                    ? System.Drawing.Color.FromArgb(27, 29, 33)
                    : System.Drawing.Color.White;
                await ReloadAsync();
                break;
            case SettingsArea.Rendering:
                UpdateEditorHeader();
                await ReloadAsync();
                break;
        }
    }

    private void Watch(string path)
    {
        if (IsUntitled)
        {
            StopWatching(); // no file to watch until it is saved
            return;
        }
        if (Settings.Current.AutoReload && _watcher != null &&
            string.Equals(_watchedPath, path, StringComparison.OrdinalIgnoreCase))
            return;

        StopWatching();
        if (!Settings.Current.AutoReload)
            return;

        string? directory = Path.GetDirectoryName(path);
        if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
            return;

        try
        {
            var watcher = new FileSystemWatcher(directory, Path.GetFileName(path))
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName | NotifyFilters.CreationTime
            };
            watcher.Changed += (_, _) => Dispatcher.BeginInvoke(ScheduleReload);
            watcher.Created += (_, _) => Dispatcher.BeginInvoke(ScheduleReload);
            // Many editors save by writing a temporary file and renaming it over the original.
            watcher.Renamed += (_, e) =>
            {
                if (string.Equals(e.FullPath, path, StringComparison.OrdinalIgnoreCase))
                    Dispatcher.BeginInvoke(ScheduleReload);
            };
            watcher.Deleted += (_, _) => Dispatcher.BeginInvoke(() =>
            {
                if (!File.Exists(path))
                    SetStatus(Loc.Get("FileGone"), true);
            });
            watcher.EnableRaisingEvents = true;
            _watcher = watcher;
            _watchedPath = path;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or PlatformNotSupportedException)
        {
            System.Diagnostics.Debug.WriteLine($"Watcher: {ex.Message}");
        }
    }

    private void ScheduleReload()
    {
        if (_closed)
            return;
        _reloadTimer.Stop();
        _reloadTimer.Start();
    }

    private void StopWatching()
    {
        if (_watcher is null)
            return;
        _watcher.EnableRaisingEvents = false;
        _watcher.Dispose();
        _watcher = null;
        _watchedPath = null;
    }

    private void SetBusy(bool busy)
    {
        IsBusy = busy;
        Busy.Visibility = busy ? Visibility.Visible : Visibility.Hidden;
        RaiseStateChanged();
    }

    private void SetStatus(string? text, bool isError)
    {
        StatusText = text;
        StatusIsError = isError && text != null;
        RaiseStateChanged();
    }

    private void RaiseStateChanged()
    {
        if (!_closed)
            StateChanged?.Invoke(this);
    }

    public void Close()
    {
        _closed = true;
        _reloadTimer.Stop();
        _liveTimer.Stop();
        StopWatching();
        foreach (var page in _pages)
            PreviewServer.Unregister(page.Token);
        _pages.Clear();
        Web.Dispose();
    }

    // ---------- Editor panel ----------

    public void ToggleEditor()
    {
        if (IsEditorOpen)
            CloseEditor();
        else
            _ = OpenEditorAsync();
    }

    public async Task OpenEditorAsync()
    {
        if (CurrentPath is null)
            return;
        if (!IsEditorOpen)
        {
            EditorPanel.Visibility = Visibility.Visible;
            Splitter.Visibility = Visibility.Visible;
            SplitterColumn.Width = GridLength.Auto;
            EditorColumn.Width = new GridLength(1, GridUnitType.Star);
            EditorColumn.MinWidth = 220;
            UpdateEditorHeader();

            if (_buffer != null && _bufferPath == CurrentPath)
                ShowInEditor(_buffer, force: true);
            else if (_diskText != null)
                ShowInEditor(_diskText, force: true);
            else
                await LoadEditorFromDiskAsync();
            RaiseStateChanged();
        }
        Editor.Focus();
    }

    public void CloseEditor()
    {
        // Unsaved text stays in the tab (marked with •) and can still be saved with Ctrl+S.
        EditorPanel.Visibility = Visibility.Collapsed;
        Splitter.Visibility = Visibility.Collapsed;
        SplitterColumn.Width = new GridLength(0);
        EditorColumn.MinWidth = 0;
        EditorColumn.Width = new GridLength(0);
        RaiseStateChanged();
        FocusPreview();
    }

    private async Task LoadEditorFromDiskAsync()
    {
        if (CurrentPath is not string path || IsUntitled)
            return;
        try
        {
            (string text, _diskHasBom) = await ReadTextAsync(path);
            if (path != CurrentPath)
                return;
            _diskText = text;
            ShowInEditor(text, force: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SetStatus(Loc.Format("FileReadError", Path.GetFileName(path), ex.Message), true);
        }
    }

    /// <summary>Puts text in the editor without counting it as an edit. Unsaved edits are kept unless forced.</summary>
    private void ShowInEditor(string text, bool force = false)
    {
        // Same text with other line endings (saving turns typed LF into the file's CRLF): leave it, so the caret stays put.
        if (!IsEditorOpen || (!force && IsDirty) || Normalize(Editor.Text) == Normalize(text))
            return;
        _syncingEditor = true;
        try
        {
            int caret = Editor.CaretIndex;
            Editor.Text = text;
            Editor.CaretIndex = Math.Min(caret, text.Length);
        }
        finally
        {
            _syncingEditor = false;
        }
    }

    private void UpdateEditorHeader()
    {
        if (CurrentPath != null)
            EditorTitle.Text = Path.GetFileName(CurrentPath);
        EditorTitle.ToolTip = CurrentPath;
        EditorNote.Visibility = Settings.Current.Renderer == RendererKind.GitHub ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Editor_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_syncingEditor || CurrentPath is null)
            return;
        _buffer = Editor.Text;
        _bufferPath = CurrentPath;
        RaiseStateChanged();

        // The GitHub API has an hourly limit, so it renders on save instead of while typing.
        _liveTimer.Stop();
        if (Settings.Current.Renderer != RendererKind.GitHub)
            _liveTimer.Start();
    }

    private void CloseEditor_Click(object sender, RoutedEventArgs e) => CloseEditor();

    private void EditorSave_Click(object sender, RoutedEventArgs e) => Save(saveAs: false);

    // ---------- Saving ----------

    /// <summary>
    /// Writes the text to the file. A pasted document, or <paramref name="saveAs"/>, asks where first.
    /// Returns false if the user cancelled or the file could not be written.
    /// </summary>
    public bool Save(bool saveAs)
    {
        if (CurrentPath is not string path)
            return false;

        string? text = _buffer != null && _bufferPath == path ? _buffer : _diskText;
        if (text is null)
            return true; // nothing loaded, nothing to save
        if (!IsDirty && !saveAs)
            return true;

        var owner = Window.GetWindow(this);
        string target = path;
        if (IsUntitled || saveAs)
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Title = Loc.Get("SaveTitle"),
                Filter = Loc.Get("SaveFilter"),
                DefaultExt = ".md",
                AddExtension = true,
                InitialDirectory = Path.GetDirectoryName(path),
                FileName = IsUntitled ? SuggestFileName(text) ?? Path.GetFileName(path) : Path.GetFileName(path)
            };
            if (dialog.ShowDialog(owner) != true)
                return false;
            target = dialog.FileName;
        }

        // Keep the file's line endings; the editor itself always types CRLF.
        bool crlf = (IsUntitled ? text : _diskText ?? text).Contains("\r\n");
        string output = Normalize(text);
        if (crlf)
            output = output.Replace("\n", "\r\n");

        try
        {
            File.WriteAllText(target, output, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: _diskHasBom && !IsUntitled));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            MessageBox.Show(owner, Loc.Format("SaveFailed", Path.GetFileName(target), ex.Message), "Markdown View",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }

        bool moved = !string.Equals(target, path, StringComparison.OrdinalIgnoreCase);
        _diskText = output;
        _buffer = null;
        _changedOnDisk = false;
        IsUntitled = false;
        if (moved)
        {
            SetCurrentPath(target);
            RecentFiles.Add(target);
            UpdateEditorHeader();
        }
        else
        {
            Watch(target);
        }
        SetStatus(null, false);
        _ = ReloadAsync(); // relative links and images now resolve from the file's folder
        return true;
    }

    /// <summary>Asks to save unsaved text before the tab closes. False means: don't close.</summary>
    public bool ConfirmClose()
    {
        if (!IsDirty || CurrentPath is null)
            return true;
        var answer = MessageBox.Show(Window.GetWindow(this), Loc.Format("SaveChanges", Path.GetFileName(CurrentPath)), "Markdown View",
            MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
        return answer switch
        {
            MessageBoxResult.Yes => Save(saveAs: false),
            MessageBoxResult.No => true,
            _ => false
        };
    }

    private static string Normalize(string text) => text.Replace("\r\n", "\n");

    /// <summary>A file name from the document's first heading, if it has one.</summary>
    internal static string? SuggestFileName(string text)
    {
        foreach (string raw in text.Split('\n').Take(40))
        {
            string line = raw.Trim();
            if (!line.StartsWith('#'))
                continue;
            string title = line.TrimStart('#').Trim().TrimEnd('#').Trim();
            foreach (char c in Path.GetInvalidFileNameChars())
                title = title.Replace(c, ' ');
            title = string.Join(' ', title.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Trim('.', ' ');
            if (title.Length > 60)
                title = title[..60].Trim();
            return title.Length == 0 ? null : title + ".md";
        }
        return null;
    }
}
