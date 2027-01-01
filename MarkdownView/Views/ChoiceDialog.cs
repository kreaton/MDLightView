using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using MarkdownView.Services;

namespace MarkdownView.Views;

/// <summary>
/// A question with a row of buttons. The rightmost is the default (Enter). The _ in a button's text gives
/// it an Alt key, whose letter is always underlined.
/// </summary>
public sealed class ChoiceDialog : Window
{
    private const int SwRestore = 9; // back to maximized if it was maximized

    private int? _choice;

    private ChoiceDialog(Window owner, string question, (string Key, bool Enabled)[] choices, int cancelChoice)
    {
        Owner = owner;
        Title = "Markdown View";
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
                Content = Label(text),
                IsEnabled = choices[i].Enabled,
                MinWidth = 110,
                Margin = new Thickness(i == 0 ? 0 : 8, 0, 0, 0)
            };
            System.Windows.Automation.AutomationProperties.SetName(button, text.Replace("_", ""));
            if (text.IndexOf('_') is >= 0 and var mark)
                AccessKeyManager.Register(text.Substring(mark + 1, 1), button);
            button.Click += (_, _) =>
            {
                _choice = choice;
                Close();
            };
            if (i == choices.Length - 1)
            {
                button.IsDefault = true;
                // WPF draws the focus frame only after keyboard use, so the accent colour marks the default.
                button.SetResourceReference(StyleProperty, "AccentButtonStyle");
                Loaded += (_, _) => button.Focus();
            }
            if (i == cancelChoice)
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
    /// Asks and returns the index of the chosen button. Esc and the dialog's own close button count as
    /// choosing <paramref name="cancelChoice"/>.
    /// </summary>
    public static int Ask(Window owner, string question, int cancelChoice, params (string Key, bool Enabled)[] choices)
    {
        if (owner.WindowState == WindowState.Minimized)
            ShowWindow(new WindowInteropHelper(owner).Handle, SwRestore); // closed from the taskbar: the question must be visible
        var dialog = new ChoiceDialog(owner, question, choices, cancelChoice);
        dialog.ShowDialog();
        return dialog._choice ?? cancelChoice;
    }

    /// <summary>The text with its Alt letter underlined; WPF's own access keys show the line only after Alt is pressed.</summary>
    private static TextBlock Label(string text)
    {
        var label = new TextBlock();
        int mark = text.IndexOf('_');
        if (mark < 0)
        {
            label.Text = text;
            return label;
        }
        label.Inlines.Add(new Run(text[..mark]));
        label.Inlines.Add(new Run(text.Substring(mark + 1, 1)) { TextDecorations = TextDecorations.Underline });
        label.Inlines.Add(new Run(text[(mark + 2)..]));
        return label;
    }

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr window, int command);
}
