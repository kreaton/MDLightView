using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MDLightView.Services;

namespace MDLightView.Views;

/// <summary>A tab header in the tab strip: icon, title and close button.</summary>
public sealed class TabChip : Border
{
    private readonly TextBlock _title;
    private readonly Button _close;
    private readonly Border _indicator;
    private bool _selected;

    public TabChip(string glyph)
    {
        Margin = new Thickness(0, 0, 2, 0);
        CornerRadius = new CornerRadius(6, 6, 0, 0);
        Padding = new Thickness(10, 3, 4, 0);
        MinWidth = 90;
        MaxWidth = 260;
        AllowDrop = true;
        Background = System.Windows.Media.Brushes.Transparent;

        var icon = new TextBlock
        {
            Text = glyph,
            FontFamily = (System.Windows.Media.FontFamily)Application.Current.FindResource("IconFont"),
            FontSize = 13,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 7, 0)
        };
        icon.SetResourceReference(TextBlock.ForegroundProperty, "AppAccentBrush");

        _title = new TextBlock
        {
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };

        var close = _close = new Button
        {
            Style = (Style)Application.Current.FindResource("TabCloseButton"),
            ToolTip = Loc.Get("CloseTab")
        };
        close.Click += (_, _) => CloseRequested?.Invoke(this);

        _indicator = new Border { Height = 2, CornerRadius = new CornerRadius(1), Margin = new Thickness(0, 3, 6, 0) };

        var row = new DockPanel { Height = 30 };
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

        _title.FontWeight = _selected ? FontWeights.SemiBold : FontWeights.Normal;
    }
}
