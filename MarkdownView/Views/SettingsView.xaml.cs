using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using MarkdownView.Rendering;
using MarkdownView.Services;

namespace MarkdownView.Views;

/// <summary>Settings tab. Every change is saved and applied at once.</summary>
public partial class SettingsView : UserControl
{
    private bool _loading;
    private readonly LanguagePreference _startupLanguage = Settings.Current.Language;

    public SettingsView()
    {
        InitializeComponent();

        Fill(ThemeBox, (ThemePreference.System, "ThemeSystem"), (ThemePreference.Light, "ThemeLight"), (ThemePreference.Dark, "ThemeDark"));
        AddLanguage(LanguagePreference.Auto, new LanguageOption(Loc.Get("LangAuto"), null, false));
        foreach (var language in Loc.Languages)
            AddLanguage(language.Id, new LanguageOption(language.NativeName, Flags.For(language.Code), language.AiTranslated));
        Fill(RendererBox, (RendererKind.Markdig, "RendererMarkdig"), (RendererKind.GitHub, "RendererGitHub"));
        Numbers(MaxRecentBox, 5, 10, 15, 20, 30, 50);
        Numbers(CacheDaysBox, 1, 3, 7, 14, 30, 90);
        Numbers(CacheSizeBox, 10, 25, 50, 100, 250, 500);
        Numbers(PdfMarginBox, 0, 5, 10, 15, 20, 25);

        DataFolderText.Text = Settings.DataFolder;
        LoadValues();

        Hook(ThemeBox, v => Settings.Update(s => s.Theme = (ThemePreference)v, SettingsArea.Theme));
        Hook(LanguageBox, v =>
        {
            Settings.Update(s => s.Language = (LanguagePreference)v, SettingsArea.Language);
            LanguageNote.Visibility = Settings.Current.Language != _startupLanguage ? Visibility.Visible : Visibility.Collapsed;
        });
        Hook(RendererBox, v =>
        {
            if ((RendererKind)v == RendererKind.GitHub && !MainWindow.ConfirmGitHub(Window.GetWindow(this)))
            {
                LoadValues();
                return;
            }
            Settings.Update(s => s.Renderer = (RendererKind)v, SettingsArea.Rendering);
        });
        Hook(MaxRecentBox, v => Settings.Update(s => s.MaxRecentFiles = (int)v, SettingsArea.RecentFiles));
        Hook(CacheDaysBox, v => Settings.Update(s => s.CacheDays = (int)v, SettingsArea.Cache));
        Hook(CacheSizeBox, v => Settings.Update(s => s.CacheSizeMB = (int)v, SettingsArea.Cache));
        Hook(PdfMarginBox, v => Settings.Update(s => s.PdfMarginMm = (int)v, SettingsArea.Other));

        Hook(HardBreaksBox, v => Settings.Update(s => s.HardLineBreaks = v, SettingsArea.Rendering));
        Hook(HighlightBox, v => Settings.Update(s => s.SyntaxHighlighting = v, SettingsArea.Rendering));
        Hook(MermaidBox, v => Settings.Update(s => s.MermaidDiagrams = v, SettingsArea.Rendering));
        Hook(RemoteImagesBox, v => Settings.Update(s => s.RemoteImages = v, SettingsArea.Rendering));
        Hook(AutoReloadBox, v => Settings.Update(s => s.AutoReload = v, SettingsArea.AutoReload));
        Hook(LinksInNewTabBox, v => Settings.Update(s => s.LinksInNewTab = v, SettingsArea.Other));
        Hook(SingleInstanceBox, v => Settings.Update(s => s.SingleInstance = v, SettingsArea.Other));
        Hook(RestoreSessionBox, v => Settings.Update(s => s.RestoreSession = v, SettingsArea.Other));
        Hook(RememberWindowBox, v => Settings.Update(s => s.RememberWindow = v, SettingsArea.Other));
        Hook(EditorPathBox, v => Settings.Update(s => s.EditorPath = string.IsNullOrWhiteSpace(v) ? AppSettings.DefaultEditor : v.Trim(), SettingsArea.Other));
        Hook(EditorArgsBox, v => Settings.Update(s => s.EditorArguments = v, SettingsArea.Other));

        // The renderer can also be switched from the toolbar.
        Settings.Changed += OnSettingsChanged;
        Unloaded += (_, _) => Settings.Changed -= OnSettingsChanged;
        Loaded += (_, _) =>
        {
            Settings.Changed -= OnSettingsChanged;
            Settings.Changed += OnSettingsChanged;
            UpdateCacheInfo();
        };
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible)
            {
                UpdateCacheInfo();
                UpdateAssociation(); // the user may have changed the default app in Windows meanwhile
            }
        };
        UpdateAssociation();
    }

    private void OnSettingsChanged(SettingsArea area)
    {
        if (!_loading)
            LoadValues();
    }

    private void LoadValues()
    {
        _loading = true;
        var s = Settings.Current;
        Select(ThemeBox, s.Theme);
        Select(LanguageBox, s.Language);
        Select(RendererBox, s.Renderer);
        SelectNumber(MaxRecentBox, s.MaxRecentFiles);
        SelectNumber(CacheDaysBox, s.CacheDays);
        SelectNumber(CacheSizeBox, s.CacheSizeMB);
        SelectNumber(PdfMarginBox, (int)Math.Round(s.PdfMarginMm));
        HardBreaksBox.IsChecked = s.HardLineBreaks;
        HighlightBox.IsChecked = s.SyntaxHighlighting;
        MermaidBox.IsChecked = s.MermaidDiagrams;
        RemoteImagesBox.IsChecked = s.RemoteImages;
        AutoReloadBox.IsChecked = s.AutoReload;
        LinksInNewTabBox.IsChecked = s.LinksInNewTab;
        SingleInstanceBox.IsChecked = s.SingleInstance;
        RestoreSessionBox.IsChecked = s.RestoreSession;
        RememberWindowBox.IsChecked = s.RememberWindow;
        // Don't overwrite a box the user is typing in (an empty path is saved as Notepad).
        if (!EditorPathBox.IsKeyboardFocusWithin)
            EditorPathBox.Text = s.EditorPath;
        if (!EditorArgsBox.IsKeyboardFocusWithin)
            EditorArgsBox.Text = s.EditorArguments;
        _loading = false;
    }

    private void UpdateCacheInfo()
    {
        var (count, bytes) = MarkdownRenderer.GitHubCache.Info();
        CacheInfo.Text = Loc.Format("CacheInfo", count, bytes / 1024.0 / 1024.0);
    }

    private static void Fill<T>(ComboBox box, params (T Value, string Key)[] items) where T : notnull
    {
        foreach (var (value, key) in items)
            box.Items.Add(new ComboBoxItem { Content = Loc.Get(key), Tag = value });
    }

    private void AddLanguage(LanguagePreference id, LanguageOption option)
    {
        var item = new ComboBoxItem { Content = option, Tag = id };
        TextSearch.SetText(item, option.Name); // type a letter to jump to a language
        System.Windows.Automation.AutomationProperties.SetName(item, option.Name);
        LanguageBox.Items.Add(item);
    }

    private static void Numbers(ComboBox box, params int[] values)
    {
        foreach (int value in values)
            box.Items.Add(new ComboBoxItem { Content = value.ToString(CultureInfo.CurrentCulture), Tag = value });
    }

    private static void Select(ComboBox box, object value) =>
        box.SelectedItem = box.Items.OfType<ComboBoxItem>().FirstOrDefault(i => Equals(i.Tag, value));

    private static void SelectNumber(ComboBox box, int value)
    {
        var items = box.Items.OfType<ComboBoxItem>().ToList();
        if (items.All(i => (int)i.Tag != value))
        {
            // Keep a value that was set outside the list (e.g. by editing settings.json).
            var custom = new ComboBoxItem { Content = value.ToString(CultureInfo.CurrentCulture), Tag = value };
            int index = items.FindIndex(i => (int)i.Tag > value);
            box.Items.Insert(index < 0 ? items.Count : index, custom);
        }
        Select(box, value);
    }

    private void Hook(ComboBox box, Action<object> apply) =>
        box.SelectionChanged += (_, _) =>
        {
            if (!_loading && box.SelectedItem is ComboBoxItem { Tag: { } value })
            {
                _loading = true;
                try { apply(value); }
                finally { _loading = false; }
            }
        };

    private void Hook(CheckBox box, Action<bool> apply)
    {
        void Changed(object sender, RoutedEventArgs e)
        {
            if (_loading)
                return;
            _loading = true;
            try { apply(box.IsChecked == true); }
            finally { _loading = false; }
        }
        box.Checked += Changed;
        box.Unchecked += Changed;
    }

    private void Hook(TextBox box, Action<string> apply)
    {
        box.TextChanged += (_, _) =>
        {
            if (_loading)
                return;
            _loading = true;
            try { apply(box.Text); }
            finally { _loading = false; }
        };
        box.LostKeyboardFocus += (_, _) => LoadValues(); // show "notepad.exe" again if the box was cleared
    }

    private void BrowseEditor_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = Loc.Get("EditorFilter") };
        string current = Environment.ExpandEnvironmentVariables(Settings.Current.EditorPath.Trim('"'));
        if (Path.IsPathRooted(current) && File.Exists(current))
        {
            dialog.InitialDirectory = Path.GetDirectoryName(current);
            dialog.FileName = Path.GetFileName(current);
        }
        else
            dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        if (dialog.ShowDialog(Window.GetWindow(this)) != true)
            return;
        Settings.Update(s => s.EditorPath = dialog.FileName, SettingsArea.Other);
        LoadValues();
    }

    private void UseNotepad_Click(object sender, RoutedEventArgs e)
    {
        Settings.Update(s =>
        {
            s.EditorPath = AppSettings.DefaultEditor;
            s.EditorArguments = AppSettings.DefaultEditorArguments;
        }, SettingsArea.Other);
        LoadValues();
    }

    private void UpdateAssociation()
    {
        var state = FileAssociation.State;
        AssocBox.IsChecked = state != AssociationState.NotRegistered;
        AssocStatus.Text = Loc.Get(state switch
        {
            AssociationState.Default => "AssocIsDefault",
            AssociationState.Registered => "AssocIsRegistered",
            _ => "AssocNotRegistered"
        });
        AssocDefaultButton.Visibility = state == AssociationState.Registered ? Visibility.Visible : Visibility.Collapsed;
    }

    private void AssocBox_Click(object sender, RoutedEventArgs e)
    {
        if (AssocBox.IsChecked == true)
            MainWindow.AssociateMarkdownFiles(Window.GetWindow(this));
        else
            FileAssociation.Unregister();
        UpdateAssociation();
    }

    private void AssocDefault_Click(object sender, RoutedEventArgs e) => FileAssociation.OpenDefaultAppsSettings();

    private void RestartNow_Click(object sender, RoutedEventArgs e) => Program.Restart(openSettings: true);

    private void ClearRecent_Click(object sender, RoutedEventArgs e) => RecentFiles.Clear();

    private void ClearCache_Click(object sender, RoutedEventArgs e)
    {
        MarkdownRenderer.GitHubCache.Clear();
        UpdateCacheInfo();
    }

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(Window.GetWindow(this), Loc.Get("ResetConfirm"), "Markdown View",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        Settings.ResetToDefaults();
        LoadValues();
    }

    private void DataFolder_Click(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(Settings.DataFolder);
        Process.Start(new ProcessStartInfo("explorer.exe", "\"" + Settings.DataFolder + "\"") { UseShellExecute = false });
    }
}

/// <summary>A row in the language list; drawn by the DataTemplate in SettingsView.xaml.</summary>
public sealed class LanguageOption(string name, System.Windows.Media.ImageSource? flag, bool aiTranslated)
{
    public string Name { get; } = name;
    public System.Windows.Media.ImageSource? Flag { get; } = flag;
    public Visibility GlobeVisibility => Flag is null ? Visibility.Visible : Visibility.Collapsed;
    public Visibility AiVisibility => aiTranslated ? Visibility.Visible : Visibility.Collapsed;
    public override string ToString() => Name; // screen readers and keyboard search
}
