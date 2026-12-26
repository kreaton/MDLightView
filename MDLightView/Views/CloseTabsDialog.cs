using System.Windows;
using System.Windows.Controls;
using MDLightView.Services;

namespace MDLightView.Views;

public enum CloseTabsChoice
{
    None,
    Others,
    All
}

/// <summary>Asks whether to close the other tabs, all tabs or none. Enter and Esc close none; the others have Alt keys (the _ in their text).</summary>
public sealed class CloseTabsDialog : Window
{
    private CloseTabsChoice _choice = CloseTabsChoice.None;

    private CloseTabsDialog(Window owner, bool hasOthers)
    {
        Owner = owner;
        Title = "MD LightView";
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SizeToContent = SizeToContent.WidthAndHeight;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        SourceInitialized += (_, _) => ThemeService.ApplyTitleBar(this);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var others = AddButton(buttons, "CloseOthers", CloseTabsChoice.Others);
        others.IsEnabled = hasOthers;
        AddButton(buttons, "CloseAll", CloseTabsChoice.All);
        var leave = AddButton(buttons, "LeaveAsIs", CloseTabsChoice.None);
        leave.IsDefault = true;
        leave.IsCancel = true;
        // WPF draws the focus frame only after keyboard use, so the accent colour marks the default.
        leave.SetResourceReference(StyleProperty, "AccentButtonStyle");

        var content = new StackPanel { Margin = new Thickness(24, 20, 24, 20) };
        content.Children.Add(new TextBlock
        {
            Text = Loc.Get("CloseTabsQuestion"),
            FontSize = 15,
            Margin = new Thickness(0, 0, 0, 20)
        });
        content.Children.Add(buttons);
        Content = content;

        Loaded += (_, _) => leave.Focus();
    }

    public static CloseTabsChoice Ask(Window owner, bool hasOthers)
    {
        var dialog = new CloseTabsDialog(owner, hasOthers);
        dialog.ShowDialog();
        return dialog._choice;
    }

    private Button AddButton(Panel panel, string key, CloseTabsChoice choice)
    {
        var button = new Button
        {
            Content = Loc.Get(key),
            MinWidth = 110,
            Margin = new Thickness(panel.Children.Count == 0 ? 0 : 8, 0, 0, 0)
        };
        button.Click += (_, _) =>
        {
            _choice = choice;
            Close();
        };
        panel.Children.Add(button);
        return button;
    }
}
