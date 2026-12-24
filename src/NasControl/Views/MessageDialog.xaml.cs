using System.Windows;
using NasControl.Localization;

namespace NasControl.Views;

/// <summary>Message or question in the theme and language of the app (a Windows message box follows neither).</summary>
public partial class MessageDialog : Window
{
    private MessageDialog(Window owner, string caption, string? heading, string text)
    {
        InitializeComponent();
        Owner = owner;
        Title = caption;
        Heading.Text = heading ?? caption;
        Message.Text = text;
    }

    public static void Inform(Window owner, string caption, string text)
    {
        var dialog = new MessageDialog(owner, caption, null, text);
        dialog.BackButton.Visibility = Visibility.Collapsed;
        dialog.ActionButton.Content = L.Ok;
        dialog.ActionButton.IsDefault = dialog.ActionButton.IsCancel = true;
        dialog.Loaded += (_, _) => dialog.ActionButton.Focus();
        dialog.ShowDialog();
    }

    /// <param name="actionIsDefault">False puts the focus on the way back, so a stray Enter does nothing.</param>
    public static bool Ask(Window owner, string caption, string? heading, string text, string action, string back, bool actionIsDefault)
    {
        var dialog = new MessageDialog(owner, caption, heading, text);
        dialog.ActionButton.Content = action;
        dialog.BackButton.Content = back;
        var first = actionIsDefault ? dialog.ActionButton : dialog.BackButton;
        first.IsDefault = true;
        dialog.Loaded += (_, _) => first.Focus();
        return dialog.ShowDialog() == true;
    }

    private void Action_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
