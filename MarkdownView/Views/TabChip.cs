using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MarkdownView.Services;

namespace MarkdownView.Views;

/// <summary>
/// A compact tab header in the strip under the title bar: icon, title and close button.
/// The selected tab takes the page colour and an accent line, so it joins the document below.
/// </summary>
public sealed class TabChip : Border
{
    private readonly TextBlock _icon;
    private readonly TextBlock _title;
    private readonly Button _close;
    private readonly Border _indicator;
    private bool _selected;

    public TabChip(string glyph)
    {
        Margin = new Thickness(0, 0, 2, 0);
        CornerRadius = new CornerRadius(5, 5, 0, 0);
        Padding = new Thickness(8, 1, 3, 0);
        MinWidth = 80;
        MaxWidth = 230;
        AllowDrop = true;
        Background = System.Windows.Media.Brushes.Transparent;

        var icon = _icon = new TextBlock
        {
            Text = glyph,
            FontFamily = (System.Windows.Media.FontFamily)Application.Current.FindResource("IconFont"),
            FontSize = 11,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 6, 0)
        };

        _title = new TextBlock
        {
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };

        var close = _close = new Button
        {
            Style = (Style)Application.Current.FindResource("TabCloseButton"),
            ToolTip = Loc.Get("CloseTab"),
            Width = 18,
            Height = 18,
            FontSize = 8
        };
        close.Click += (_, _) => CloseRequested?.Invoke(this);

        _indicator = new Border { Height = 2, CornerRadius = new CornerRadius(1), Margin = new Thickness(0, 1, 5, 0) };

        var row = new DockPanel { Height = 24 };
        DockPanel.SetDock(close, Dock.Right);
        DockPanel.SetDock(icon, Dock.Left);
        row.Children.Add(close);
        row.Children.Add(icon);
        row.Children.Add(_title);

        var stack = new DockPanel();
        DockPanel.SetDock(_indicator, Dock.Bottom);
        stack.Children.Add(_indicator);
        stack.Children.Add(row);
        Child = stack;

        MouseEnter += (_, _) => UpdateLook();
        MouseLeave += (_, _) => UpdateLook();
        MouseDown += OnMouseDown;
        UpdateLook();
    }

    public event Action<TabChip>? Activated;
    public event Action<TabChip>? CloseRequested;

    public string Title
    {
        get => _title.Text;
        set
        {
            _title.Text = value;
            System.Windows.Automation.AutomationProperties.SetName(_close, Loc.Get("CloseTab") + ": " + value);
            System.Windows.Automation.AutomationProperties.SetName(this, value);
        }
    }

    public bool IsSelected
    {
        get => _selected;
        set
        {
            _selected = value;
            UpdateLook();
        }
    }

    private void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
            Activated?.Invoke(this);
        else if (e.ChangedButton == MouseButton.Middle)
        {
            CloseRequested?.Invoke(this);
            e.Handled = true;
        }
    }

    private void UpdateLook()
    {
        if (_selected)
            SetResourceReference(BackgroundProperty, "AppTabSelectedBrush");
        else if (IsMouseOver)
            SetResourceReference(BackgroundProperty, "AppTabHoverBrush");
        else
            Background = System.Windows.Media.Brushes.Transparent;

        if (_selected)
            _indicator.SetResourceReference(Border.BackgroundProperty, "AppAccentBrush");
        else
            _indicator.Background = System.Windows.Media.Brushes.Transparent;

        _icon.SetResourceReference(TextBlock.ForegroundProperty, _selected ? "AppAccentBrush" : "AppMutedTextBrush");
        _title.SetResourceReference(TextBlock.ForegroundProperty, _selected ? "TextFillColorPrimaryBrush" : "AppMutedTextBrush");
        _title.FontWeight = _selected ? FontWeights.SemiBold : FontWeights.Normal;
    }
}
