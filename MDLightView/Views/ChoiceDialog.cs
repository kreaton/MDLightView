using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using MDLightView.Services;

namespace MDLightView.Views;

/// <summary>A question with a row of buttons. The _ in a button's text gives it an Alt key.</summary>
public sealed class ChoiceDialog : Window
{
    private const int SwRestore = 9; // back to maximized if it was maximized

    private int? _choice;

    private ChoiceDialog(Window owner, string question, (string Key, bool Enabled)[] choices, int defaultChoice)
    {
        Owner = owner;
        Title = "MD LightView";
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SizeToContent = SizeToContent.WidthAndHeight;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        SourceInitialized += (_, _) => ThemeService.ApplyTitleBar(this);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        for (int i = 0; i < choices.Length; i++)
        {
            int choice = i;
            string text = Loc.Get(choices[i].Key);
            var button = new Button
            {
                Content = new AccessText { Text = text }, // the accent style would show the _ of a plain string
                IsEnabled = choices[i].Enabled,
                MinWidth = 110,
                Margin = new Thickness(i == 0 ? 0 : 8, 0, 0, 0)
            };
            System.Windows.Automation.AutomationProperties.SetName(button, text.Replace("_", ""));
            button.Click += (_, _) =>
            {
                _choice = choice;
                Close();
            };
            if (i == defaultChoice)
            {
                button.IsDefault = true;
                // WPF draws the focus frame only after keyboard use, so the accent colour marks the default.
                button.SetResourceReference(StyleProperty, "AccentButtonStyle");
                Loaded += (_, _) => button.Focus();
            }
            if (i == choices.Length - 1)
                button.IsCancel = true;
            buttons.Children.Add(button);
        }

        var content = new StackPanel { Margin = new Thickness(24, 20, 24, 20) };
        content.Children.Add(new TextBlock
        {
            Text = Loc.Get(question),
            FontSize = 15,
            Margin = new Thickness(0, 0, 0, 20)
        });
        content.Children.Add(buttons);
        Content = content;
    }

    /// <summary>
    /// Asks and returns the index of the chosen button. The last one is the way out: Esc and the
    /// dialog's own close button count as choosing it.
    /// </summary>
    public static int Ask(Window owner, string question, int defaultChoice, params (string Key, bool Enabled)[] choices)
    {
        if (owner.WindowState == WindowState.Minimized)
            ShowWindow(new WindowInteropHelper(owner).Handle, SwRestore); // closed from the taskbar: the question must be visible
        var dialog = new ChoiceDialog(owner, question, choices, defaultChoice);
        dialog.ShowDialog();
        return dialog._choice ?? choices.Length - 1;
    }

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr window, int command);
}
