using System.Windows;
using System.Windows.Automation;

namespace NasControl.Views;

/// <summary>Small modal prompt for one value (one-off password, 2FA code).</summary>
public partial class InputDialog : Window
{
    private InputDialog(string title, string prompt, bool secret)
    {
        InitializeComponent();
        Title = Heading.Text = title;
        Prompt.Text = prompt;
        SecretBox.Visibility = secret ? Visibility.Visible : Visibility.Collapsed;
        PlainBox.Visibility = secret ? Visibility.Collapsed : Visibility.Visible;
        UIElement input = secret ? SecretBox : PlainBox;
        AutomationProperties.SetName(input, prompt);
        Loaded += (_, _) => input.Focus();
    }

    /// <returns>Entered text, or null when cancelled.</returns>
    public static string? Ask(Window owner, string title, string prompt, bool secret)
    {
        var dialog = new InputDialog(title, prompt, secret) { Owner = owner };
        if (dialog.ShowDialog() != true)
            return null;
        return secret ? dialog.SecretBox.Password : dialog.PlainBox.Text;
    }

    private void Ok_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
