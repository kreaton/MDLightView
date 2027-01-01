using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MarkdownView.Services;
using MarkdownView.Views;
using Microsoft.Win32;

namespace MarkdownView;

public partial class MainWindow : Window
{
    private const string TabDataFormat = "MarkdownView.Tab";
    private const string DocumentGlyph = "";
    private const string SettingsGlyph = "";
    private const string AboutGlyph = "";

    private static bool _gitHubConfirmed;

    private sealed record AppTab(TabChip Chip, FrameworkElement View)
    {
        public DocumentView? Document => View as DocumentView;
    }

    private readonly List<AppTab> _tabs = [];
    private readonly Stack<string> _closedDocuments = new();
    private readonly string[] _startupArgs;
    private AppTab? _selected;
    private Point _dragStart;
    private TabChip? _dragChip;
    private bool _syncingRenderer;
    private bool _askingCloseTabs;
    private string? _windowStatus;

    public MainWindow(string[] args)
    {
        _startupArgs = args;
        InitializeComponent();
        RestorePlacement();

        RendererBox.Items.Add(new ComboBoxItem { Content = Loc.Get("RendererMarkdig"), Tag = RendererKind.Markdig });
        RendererBox.Items.Add(new ComboBoxItem { Content = Loc.Get("RendererGitHub"), Tag = RendererKind.GitHub });
        SyncRendererBox();

        Settings.Changed += OnSettingsChanged;
        ThemeService.Changed += OnThemeChanged;
        RecentFiles.Changed += RefreshStartRecent;

        SourceInitialized += (_, _) => ThemeService.ApplyTitleBar(this);
        Loaded += OnLoaded;
        Closing += OnClosing;
        StateChanged += OnWindowStateChanged;
        SourceInitialized += (_, _) => OnWindowStateChanged(this, EventArgs.Empty); // a restored maximized window
        PreviewKeyDown += OnPreviewKeyDown;
        DragOver += OnWindowDragOver;
        Drop += OnWindowDrop;

        RefreshStartRecent();
        UpdateUi();
    }

    // ---------- Opening documents ----------

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var settings = Settings.Current;
        bool restarted = _startupArgs.Contains(Program.RestoreSessionArg);
        if ((settings.RestoreSession || restarted) && settings.Session.Count > 0)
        {
            var session = settings.Session.Where(File.Exists).ToList();
            foreach (string path in session)
                OpenDocument(path, activate: false);
            int active = Math.Clamp(settings.SessionActiveIndex, 0, Math.Max(0, _tabs.Count - 1));
            if (_tabs.Count > 0)
                Select(_tabs[active]);
        }

        var args = _startupArgs.Where(a => !a.StartsWith("--", StringComparison.Ordinal)).ToArray();
        foreach (string missing in args.Where(a => !File.Exists(a) && !Directory.Exists(a)))
            ShowWindowStatus(Loc.Format("FileNotFound", missing));
        OpenFiles(args);

        // Restarted from the Settings tab: come back to it.
        if (_startupArgs.Contains(Program.OpenSettingsArg))
            Settings_Click(this, e);

        if (Program.IsFirstRun && FileAssociation.State == AssociationState.NotRegistered)
            Dispatcher.BeginInvoke(OfferFileAssociation, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
    }

    /// <summary>The installer has no options page, so the optional .md association is offered on first start.</summary>
    private void OfferFileAssociation()
    {
        if (MessageBox.Show(this, Loc.Get("AssocOffer"), "Markdown View", MessageBoxButton.YesNo,
                MessageBoxImage.Question, MessageBoxResult.Yes) != MessageBoxResult.Yes)
            return;
        AssociateMarkdownFiles(this);
    }

    /// <summary>Registers the association, and opens Windows Settings if the user must confirm the default.</summary>
    internal static void AssociateMarkdownFiles(Window owner)
    {
        try
        {
            if (FileAssociation.Register())
                return;
            MessageBox.Show(owner, Loc.Get("AssocConfirmInWindows"), "Markdown View", MessageBoxButton.OK, MessageBoxImage.Information);
            FileAssociation.OpenDefaultAppsSettings();
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException)
        {
            MessageBox.Show(owner, Loc.Format("AssocFailed", ex.Message), "Markdown View", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    /// <summary>Files or folders handed over by a second launch of the app.</summary>
    public void OpenFromOtherInstance(string[] paths)
    {
        OpenFiles(paths.Where(p => !p.StartsWith("--", StringComparison.Ordinal)));
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Activate();
        Topmost = true;
        Topmost = false;
        Focus();
    }

    private void OpenFiles(IEnumerable<string> paths)
    {
        foreach (string path in paths)
        {
            if (Directory.Exists(path))
            {
                foreach (string file in Directory.EnumerateFiles(path).Where(FileTypes.IsMarkdown).Order().Take(30))
                    OpenDocument(file);
            }
            else if (File.Exists(path))
            {
                OpenDocument(path);
            }
        }
    }

    private void OpenDocument(string path, string? fragment = null, bool activate = true)
    {
        string full;
        try
        {
            full = Path.GetFullPath(path);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            ShowWindowStatus(Loc.Format("FileNotFound", path));
            return;
        }

        var existing = _tabs.FirstOrDefault(t =>
            string.Equals(t.Document?.CurrentPath, full, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            if (activate)
                Select(existing);
            if (fragment != null)
                _ = existing.Document!.OpenAsync(full, fragment);
            return;
        }

        var view = new DocumentView();
        var chip = new TabChip(DocumentGlyph) { Title = Path.GetFileName(full), ToolTip = full };
        view.StateChanged += OnDocumentStateChanged;
        view.OpenInNewTabRequested += (p, f) => OpenDocument(p, f);
        AddTab(new AppTab(chip, view), activate);
        _ = view.OpenAsync(full, fragment);
    }

    private void OpenSingletonTab<T>(string glyph, string titleKey) where T : FrameworkElement, new()
    {
        var existing = _tabs.FirstOrDefault(t => t.View is T);
        if (existing != null)
        {
            Select(existing);
            return;
        }
        AddTab(new AppTab(new TabChip(glyph) { Title = Loc.Get(titleKey) }, new T()), activate: true);
    }

    // ---------- Tabs ----------

    private void AddTab(AppTab tab, bool activate)
    {
        int index = _selected is null ? _tabs.Count : _tabs.IndexOf(_selected) + 1;
        if (!activate)
            index = _tabs.Count;

        _tabs.Insert(index, tab);
        TabStrip.Children.Insert(index, tab.Chip);
        tab.View.Visibility = Visibility.Collapsed;
        Pages.Children.Add(tab.View);
        WireChip(tab);

        if (activate || _selected is null)
            Select(tab);
        else
            UpdateUi();
    }

    private void WireChip(AppTab tab)
    {
        var chip = tab.Chip;
        chip.Activated += _ => Select(tab);
        chip.CloseRequested += _ => CloseTab(tab);
        chip.PreviewMouseLeftButtonDown += (_, e) =>
        {
            _dragStart = e.GetPosition(this);
            _dragChip = chip;
        };
        chip.PreviewMouseLeftButtonUp += (_, _) => _dragChip = null;
        chip.PreviewMouseMove += (_, e) =>
        {
            if (_dragChip != chip || e.LeftButton != MouseButtonState.Pressed)
                return;
            var delta = e.GetPosition(this) - _dragStart;
            if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance)
                return;
            _dragChip = null;
            DragDrop.DoDragDrop(chip, new DataObject(TabDataFormat, chip), DragDropEffects.Move);
        };
        chip.DragOver += (_, e) =>
        {
            if (e.Data.GetDataPresent(TabDataFormat))
            {
                e.Effects = DragDropEffects.Move;
                e.Handled = true;
                if (e.Data.GetData(TabDataFormat) is TabChip source && source != chip)
                    MoveTab(source, _tabs.FindIndex(t => t.Chip == chip));
            }
        };
        chip.Drop += (_, e) =>
        {
            if (e.Data.GetDataPresent(TabDataFormat))
                e.Handled = true;
        };
        chip.ContextMenuOpening += (_, _) => chip.ContextMenu = BuildTabMenu(tab);
        chip.ContextMenu = new ContextMenu();
    }

    private ContextMenu BuildTabMenu(AppTab tab)
    {
        var menu = new ContextMenu();
        void Add(string key, Action action, bool enabled = true)
        {
            var item = new MenuItem { Header = Loc.Get(key), IsEnabled = enabled };
            item.Click += (_, _) => action();
            menu.Items.Add(item);
        }

        Add("CloseTab", () => CloseTab(tab));
        Add("CloseOthersMenu", () => AskCloseTabs(tab), _tabs.Count > 1);

        if (tab.Document is { IsUntitled: false, CurrentPath: string path })
        {
            menu.Items.Add(new Separator());
            Add("Edit", () => OpenInEditor(path), File.Exists(path));
            Add("CopyPath", () => Clipboard.SetText(path));
            Add("RevealInExplorer", () => FileTypes.RevealInExplorer(path), File.Exists(path));
        }
        return menu;
    }

    private void MoveTab(TabChip source, int targetIndex)
    {
        var tab = _tabs.FirstOrDefault(t => t.Chip == source);
        if (tab is null || targetIndex < 0)
            return;
        _tabs.Remove(tab);
        _tabs.Insert(targetIndex, tab);
        TabStrip.Children.Remove(source);
        TabStrip.Children.Insert(targetIndex, source);
    }

    private void Select(AppTab tab)
    {
        _selected = tab;
        foreach (var t in _tabs)
        {
            bool selected = t == tab;
            t.Chip.IsSelected = selected;
            t.View.Visibility = selected ? Visibility.Visible : Visibility.Collapsed;
        }
        tab.Chip.BringIntoView();
        UpdateUi();
        Dispatcher.BeginInvoke(() => tab.Document?.FocusPreview(), System.Windows.Threading.DispatcherPriority.Input);
    }

    /// <summary>Closes a tab. False means the user chose to keep it because of unsaved text.</summary>
    private bool CloseTab(AppTab tab)
    {
        int index = _tabs.IndexOf(tab);
        if (index < 0)
            return true;

        if (tab.Document is { } document)
        {
            if (document.IsDirty)
            {
                Select(tab); // show which document the question is about
                if (!document.ConfirmClose())
                    return false;
            }
            if (document is { CurrentPath: not null, IsUntitled: false })
                _closedDocuments.Push(document.CurrentPath);
            document.StateChanged -= OnDocumentStateChanged;
            document.Close();
        }

        _tabs.RemoveAt(index);
        TabStrip.Children.Remove(tab.Chip);
        Pages.Children.Remove(tab.View);

        if (_selected == tab)
        {
            _selected = null;
            if (_tabs.Count > 0)
                Select(_tabs[Math.Min(index, _tabs.Count - 1)]);
        }
        UpdateUi();
        return true;
    }

    /// <summary>Closes every tab but one. Cancelling a question about unsaved text stops there.</summary>
    private void CloseOtherTabs(AppTab keep)
    {
        if (_tabs.Where(t => t != keep).ToList().All(CloseTab))
            Select(keep);
    }

    /// <summary>Closes every tab, the selected one last so the others don't flash by.</summary>
    private void CloseAllTabs() => _ = _tabs.OrderBy(t => t == _selected).ToList().All(CloseTab);

    /// <summary>Ctrl+Shift+W and the tab menu: asks whether to close the tabs other than this one, all tabs or none.</summary>
    private void AskCloseTabs(AppTab? current)
    {
        if (_askingCloseTabs || current is null)
            return;
        _askingCloseTabs = true; // holding the keys down must not stack up questions
        try
        {
            switch (ChoiceDialog.Ask(this, "CloseTabsQuestion", cancelChoice: 2,
                ("CloseOthers", _tabs.Count > 1), ("CloseAll", true), ("LeaveAsIs", true)))
            {
                case 0:
                    CloseOtherTabs(current);
                    break;
                case 1:
                    CloseAllTabs();
                    break;
            }
        }
        finally
        {
            _askingCloseTabs = false;
        }
    }

    private void SelectRelative(int offset)
    {
        if (_tabs.Count < 2 || _selected is null)
            return;
        int index = (_tabs.IndexOf(_selected) + offset + _tabs.Count) % _tabs.Count;
        Select(_tabs[index]);
    }

    private void OnDocumentStateChanged(DocumentView view)
    {
        var tab = _tabs.FirstOrDefault(t => t.View == view);
        if (tab is null)
            return;
        tab.Chip.Title = view.Title;
        tab.Chip.ToolTip = view.IsUntitled ? Loc.Get("NotSaved") : view.CurrentPath;
        if (tab == _selected)
            UpdateUi();
    }

    private void UpdateUi()
    {
        bool empty = _tabs.Count == 0;
        StartPanel.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
        Pages.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;

        var document = _selected?.Document;
        bool ready = document is { HasDocument: true, IsBusy: false };
        BtnReload.IsEnabled = ready;
        BtnEdit.IsEnabled = document is { IsUntitled: false, CurrentPath: string current } && File.Exists(current);
        BtnSave.IsEnabled = document is { IsDirty: true };
        BtnEditorPanel.IsEnabled = document?.CurrentPath != null;
        BtnEditorPanel.ToolTip = Loc.Get(document is { IsEditorOpen: true } ? "EditorPanelClose" : "EditorPanel");
        BtnPrint.IsEnabled = ready;
        BtnPdf.IsEnabled = ready;

        string? status = document is null
            ? (empty ? _windowStatus : null)
            : document.StatusText ?? (document.IsBusy ? Loc.Get("Loading") : document.IsUntitled ? Loc.Get("NotSaved") : document.CurrentPath);
        bool isError = document is null ? _windowStatus != null && empty : document.StatusIsError;
        StatusText.Text = status ?? string.Empty;
        StatusIcon.Visibility = isError ? Visibility.Visible : Visibility.Collapsed;
        RendererStatus.Text = Loc.Get(Settings.Current.Renderer == RendererKind.GitHub ? "RendererGitHub" : "RendererMarkdig");

        Title = _selected is null ? "Markdown View" : _selected.Chip.Title + " – Markdown View";
    }

    private void ShowWindowStatus(string text)
    {
        _windowStatus = text;
        UpdateUi();
    }

    // ---------- Recent files ----------

    private static FrameworkElement RecentHeader(string path, bool exists)
    {
        var panel = new StackPanel { MaxWidth = 420 };
        panel.Children.Add(new TextBlock
        {
            Text = exists ? Path.GetFileName(path) : Loc.Format("Missing", Path.GetFileName(path)),
            FontWeight = FontWeights.SemiBold,
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        var folder = new TextBlock
        {
            Text = RecentFiles.DisplayFolder(path),
            FontSize = 11,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        folder.SetResourceReference(TextBlock.ForegroundProperty, "AppMutedTextBrush");
        panel.Children.Add(folder);
        return panel;
    }

    private void Recent_Click(object sender, RoutedEventArgs e)
    {
        RecentMenu.Items.Clear();
        if (RecentFiles.Items.Count == 0)
        {
            RecentMenu.Items.Add(new MenuItem { Header = Loc.Get("NoRecentFiles"), IsEnabled = false });
        }
        else
        {
            foreach (string path in RecentFiles.Items)
            {
                bool exists = File.Exists(path);
                var item = new MenuItem { Header = RecentHeader(path, exists), ToolTip = path, IsEnabled = exists };
                item.Click += (_, _) => OpenDocument(path);
                RecentMenu.Items.Add(item);
            }
            RecentMenu.Items.Add(new Separator());
            var clear = new MenuItem { Header = Loc.Get("ClearRecent") };
            clear.Click += (_, _) => RecentFiles.Clear();
            RecentMenu.Items.Add(clear);
        }

        RecentMenu.PlacementTarget = BtnRecent;
        RecentMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        RecentMenu.IsOpen = true;
    }

    private void RefreshStartRecent()
    {
        StartRecentList.Items.Clear();
        var paths = RecentFiles.Items.Where(File.Exists).Take(8).ToList();
        StartRecentHeader.Visibility = paths.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (string path in paths)
        {
            var button = new Button
            {
                Style = (Style)FindResource("ToolButton"),
                Content = RecentHeader(path, true),
                ToolTip = path,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Padding = new Thickness(12, 6, 12, 6),
                Margin = new Thickness(0, 1, 0, 1)
            };
            button.Click += (_, _) => OpenDocument(path);
            StartRecentList.Items.Add(button);
        }
    }

    // ---------- Settings and theme ----------

    private void OnSettingsChanged(SettingsArea area)
    {
        switch (area)
        {
            case SettingsArea.Theme:
                ThemeService.Apply();
                break;
            case SettingsArea.Rendering:
                SyncRendererBox();
                foreach (var document in Documents())
                    _ = document.ApplySettingsAsync(SettingsArea.Rendering);
                break;
            case SettingsArea.AutoReload:
                foreach (var document in Documents())
                    _ = document.ApplySettingsAsync(SettingsArea.AutoReload);
                break;
            case SettingsArea.RecentFiles:
                RecentFiles.Trim();
                Settings.Save();
                RefreshStartRecent();
                break;
        }
        UpdateUi();
    }

    private void OnThemeChanged()
    {
        ThemeService.ApplyTitleBar(this);
        foreach (var document in Documents())
            _ = document.ApplySettingsAsync(SettingsArea.Theme);
    }

    private IEnumerable<DocumentView> Documents() => _tabs.Select(t => t.Document).OfType<DocumentView>().ToList();

    private void SyncRendererBox()
    {
        _syncingRenderer = true;
        RendererBox.SelectedIndex = Settings.Current.Renderer == RendererKind.GitHub ? 1 : 0;
        _syncingRenderer = false;
    }

    private void RendererBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_syncingRenderer || RendererBox.SelectedItem is not ComboBoxItem { Tag: RendererKind kind } ||
            kind == Settings.Current.Renderer)
            return;

        if (kind == RendererKind.GitHub && !ConfirmGitHub(this))
        {
            SyncRendererBox();
            return;
        }
        Settings.Update(s => s.Renderer = kind, SettingsArea.Rendering);
    }

    /// <summary>Asks once per session before documents are sent to GitHub.</summary>
    internal static bool ConfirmGitHub(Window owner)
    {
        if (_gitHubConfirmed)
            return true;
        _gitHubConfirmed = MessageBox.Show(owner, Loc.Get("GitHubPrivacy"), Loc.Get("Privacy"),
            MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;
        return _gitHubConfirmed;
    }

    // ---------- Toolbar ----------

    private void Open_Click(object sender, RoutedEventArgs e) => ShowOpenDialog();

    private void ShowOpenDialog()
    {
        var dialog = new OpenFileDialog { Filter = Loc.Get("MarkdownFilter"), Multiselect = true };
        if (_selected?.Document?.CurrentPath is string current)
            dialog.InitialDirectory = Path.GetDirectoryName(current);
        if (dialog.ShowDialog(this) == true)
            OpenFiles(dialog.FileNames);
    }

    private void Reload_Click(object sender, RoutedEventArgs e) => _ = _selected?.Document?.ReloadAsync();

    private void Paste_Click(object sender, RoutedEventArgs e) => PasteFromClipboard();

    private void Save_Click(object sender, RoutedEventArgs e) => _selected?.Document?.Save(saveAs: false);

    private void EditorPanel_Click(object sender, RoutedEventArgs e) => _selected?.Document?.ToggleEditor();

    /// <summary>
    /// Ctrl+V: Markdown files copied in File Explorer open as tabs; copied text opens as a new,
    /// unsaved document that Save writes to a file.
    /// </summary>
    private void PasteFromClipboard()
    {
        try
        {
            if (Clipboard.ContainsFileDropList())
            {
                var files = Clipboard.GetFileDropList().Cast<string>()
                    .Where(f => Directory.Exists(f) || (File.Exists(f) && FileTypes.IsMarkdown(f))).ToList();
                if (files.Count > 0)
                {
                    OpenFiles(files);
                    return;
                }
            }
            if (Clipboard.ContainsText() && Clipboard.GetText() is { } text && !string.IsNullOrWhiteSpace(text))
            {
                OpenUntitled(text);
                return;
            }
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            // Another app has the clipboard open; fall through to the message.
        }
        MessageBox.Show(this, Loc.Get("ClipboardEmpty"), "Markdown View", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private int _untitledCount;

    private void OpenUntitled(string text)
    {
        // The path only names the tab and is where Save suggests to put it; nothing is written yet.
        string folder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        string path;
        do
        {
            path = Path.Combine(folder, Loc.Format("Untitled", ++_untitledCount) + ".md");
        }
        while (File.Exists(path) || _tabs.Any(t => string.Equals(t.Document?.CurrentPath, path, StringComparison.OrdinalIgnoreCase)));

        var view = new DocumentView();
        var chip = new TabChip(DocumentGlyph) { Title = "• " + Path.GetFileName(path), ToolTip = Loc.Get("NotSaved") };
        view.StateChanged += OnDocumentStateChanged;
        view.OpenInNewTabRequested += (p, f) => OpenDocument(p, f);
        AddTab(new AppTab(chip, view), activate: true);
        _ = view.OpenUntitledAsync(text, path);
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (_selected?.Document?.CurrentPath is string path)
            OpenInEditor(path);
    }

    private void OpenInEditor(string path)
    {
        try
        {
            ExternalEditor.Open(path);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            MessageBox.Show(this, Loc.Format("EditorFailed", Settings.Current.EditorPath, ex.Message), "Markdown View",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Settings_Click(object sender, RoutedEventArgs e) => OpenSingletonTab<SettingsView>(SettingsGlyph, "SettingsTab");

    private void About_Click(object sender, RoutedEventArgs e) => OpenSingletonTab<AboutView>(AboutGlyph, "AboutTab");

    private async void Print_Click(object sender, RoutedEventArgs e)
    {
        if (_selected?.Document is not { HasDocument: true } document)
            return;
        try
        {
            await document.PrintAsync();
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            MessageBox.Show(this, Loc.Format("PrintFailed", ex.Message), "Markdown View", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void ExportPdf_Click(object sender, RoutedEventArgs e)
    {
        if (_selected?.Document is not { HasDocument: true, CurrentPath: string path } document)
            return;

        var dialog = new SaveFileDialog
        {
            Title = Loc.Get("ExportPdfTitle"),
            Filter = Loc.Get("PdfFilter"),
            FileName = Path.GetFileNameWithoutExtension(path) + ".pdf",
            InitialDirectory = Path.GetDirectoryName(path),
            DefaultExt = ".pdf"
        };
        if (dialog.ShowDialog(this) != true)
            return;

        try
        {
            if (!await document.ExportPdfAsync(dialog.FileName))
                throw new InvalidOperationException(Path.GetFileName(dialog.FileName));

            if (MessageBox.Show(this, Loc.Format("PdfSaved", dialog.FileName), Loc.Get("ExportPdfTitle"),
                    MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
                Process.Start(new ProcessStartInfo(dialog.FileName) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException or
                                       System.Runtime.InteropServices.COMException or System.ComponentModel.Win32Exception)
        {
            MessageBox.Show(this, Loc.Format("PdfFailed", ex.Message), "Markdown View", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ---------- Title bar ----------

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Maximize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void CloseWindow_Click(object sender, RoutedEventArgs e) => Close();

    /// <summary>A maximized window reaches past the screen by its resize border; pull the content back inside.</summary>
    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        bool maximized = WindowState == WindowState.Maximized;
        var border = SystemParameters.WindowResizeBorderThickness;
        WindowRoot.Margin = maximized
            ? new Thickness(border.Left + 4, border.Top + 4, border.Right + 4, border.Bottom + 4)
            : new Thickness(0);
        MaximizeButton.Content = maximized ? "\uE923" : "\uE922";
        string name = Loc.Get(maximized ? "Restore" : "Maximize");
        MaximizeButton.ToolTip = name;
        System.Windows.Automation.AutomationProperties.SetName(MaximizeButton, name);
    }

    private void TabScroller_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        TabScroller.ScrollToHorizontalOffset(TabScroller.HorizontalOffset - e.Delta);
        e.Handled = true;
    }

    // ---------- Keyboard and drag and drop ----------

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        Key key = e.Key == Key.System ? e.SystemKey : e.Key;
        var modifiers = Keyboard.Modifiers;
        bool ctrl = modifiers.HasFlag(ModifierKeys.Control);
        bool shift = modifiers.HasFlag(ModifierKeys.Shift);
        bool alt = modifiers.HasFlag(ModifierKeys.Alt);
        var document = _selected?.Document;

        bool inTextBox = Keyboard.FocusedElement is System.Windows.Controls.Primitives.TextBoxBase;

        bool handled = true;
        if (ctrl && key == Key.S)
            document?.Save(saveAs: shift);
        else if (ctrl && !shift && key == Key.V && !inTextBox)
            PasteFromClipboard();
        else if (ctrl && shift && key == Key.E)
            document?.ToggleEditor();
        else if (ctrl && !shift && key == Key.O)
            ShowOpenDialog();
        else if (ctrl && shift && key == Key.W)
            Dispatcher.BeginInvoke(() => AskCloseTabs(_selected)); // after the preview has finished handling the key
        else if (ctrl && (key == Key.W || key == Key.F4))
        {
            if (_selected != null)
                CloseTab(_selected);
        }
        else if (ctrl && shift && key == Key.T)
        {
            while (_closedDocuments.Count > 0)
            {
                string path = _closedDocuments.Pop();
                if (File.Exists(path))
                {
                    OpenDocument(path);
                    break;
                }
            }
        }
        else if (ctrl && key == Key.Tab)
            SelectRelative(shift ? -1 : 1);
        else if (ctrl && key == Key.PageDown)
            SelectRelative(1);
        else if (ctrl && key == Key.PageUp)
            SelectRelative(-1);
        else if (ctrl && key is >= Key.D1 and <= Key.D9 && _tabs.Count > 0)
            Select(key == Key.D9 ? _tabs[^1] : _tabs[Math.Min(key - Key.D1, _tabs.Count - 1)]);
        else if (key == Key.F5 || (ctrl && key == Key.R))
            _ = document?.ReloadAsync();
        else if (key == Key.F4 && modifiers == ModifierKeys.None)
            Edit_Click(this, e);
        else if (ctrl && key == Key.P)
            Print_Click(this, e);
        else if (ctrl && key == Key.E)
            ExportPdf_Click(this, e);
        else if ((alt && key == Key.Left) || key == Key.BrowserBack)
            document?.GoBack();
        else if ((alt && key == Key.Right) || key == Key.BrowserForward)
            document?.GoForward();
        else if (ctrl && key == Key.OemComma)
            Settings_Click(this, e);
        else if (key == Key.F1)
            About_Click(this, e);
        else
            handled = false;

        e.Handled = handled;
    }

    private void OnWindowDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy
            : e.Data.GetDataPresent(TabDataFormat) ? DragDropEffects.Move
            : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnWindowDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] paths)
        {
            OpenFiles(paths);
            Activate();
        }
        e.Handled = true;
    }

    // ---------- Window placement and session ----------

    private void RestorePlacement()
    {
        var settings = Settings.Current;
        if (!settings.RememberWindow || settings.Window is not { Width: > 200, Height: > 150 } placement)
            return;

        var bounds = new Rect(placement.Left, placement.Top, placement.Width, placement.Height);
        var screen = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        Width = Math.Min(placement.Width, screen.Width);
        Height = Math.Min(placement.Height, screen.Height);
        if (bounds.IntersectsWith(screen))
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = placement.Left;
            Top = placement.Top;
        }
        if (placement.Maximized)
            WindowState = WindowState.Maximized;
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        var current = _selected;
        foreach (var tab in _tabs.Where(t => t.Document is { IsDirty: true }).ToList())
        {
            Select(tab);
            if (!tab.Document!.ConfirmClose())
            {
                e.Cancel = true;
                return;
            }
        }
        if (current != null && current != _selected)
            Select(current); // back from the questions about unsaved text

        var documents = _tabs.Where(t => t.Document is { CurrentPath: not null, IsUntitled: false }).ToList();
        if (AskTabsToKeep(documents) is not { } kept)
        {
            e.Cancel = true;
            return;
        }

        var settings = Settings.Current;
        var bounds = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
        settings.Window = new WindowPlacement
        {
            Left = bounds.Left,
            Top = bounds.Top,
            Width = bounds.Width,
            Height = bounds.Height,
            Maximized = WindowState == WindowState.Maximized
        };

        settings.Session = kept.Select(t => t.Document!.CurrentPath!).ToList();
        settings.SessionActiveIndex = _selected is null ? 0 : Math.Max(0, kept.IndexOf(_selected));
        Settings.Save();

        Settings.Changed -= OnSettingsChanged;
        ThemeService.Changed -= OnThemeChanged;
        RecentFiles.Changed -= RefreshStartRecent;
        foreach (var document in Documents())
            document.Close();
    }

    /// <summary>
    /// Asks which tabs to reopen at the next start. Null means: don't close the window. Only asks when a
    /// document is open, and never when the app restarts itself or Windows is shutting down.
    /// </summary>
    private List<AppTab>? AskTabsToKeep(List<AppTab> documents)
    {
        if (documents.Count == 0 || !Settings.Current.RestoreSession || Program.IsRestarting || App.IsSessionEnding)
            return documents;

        if (documents.Count == 1)
        {
            return ChoiceDialog.Ask(this, "KeepTabQuestion", cancelChoice: 0,
                ("Cancel", true), ("KeepNoTabs", true), ("KeepThisTab", true)) switch
            {
                2 => documents,
                1 => [],
                _ => null
            };
        }

        bool onDocument = _selected != null && documents.Contains(_selected);
        return ChoiceDialog.Ask(this, "KeepTabsQuestion", cancelChoice: 0,
            ("Cancel", true), ("KeepNoTabs", true), ("KeepCurrentTab", onDocument), ("KeepAllTabs", true)) switch
        {
            3 => documents,
            2 => [_selected!],
            1 => [],
            _ => null
        };
    }
}
