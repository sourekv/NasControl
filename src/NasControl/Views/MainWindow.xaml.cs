using System.Windows;

namespace NasControl.Views;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        var menu = SettingsButton.ContextMenu!;
        menu.DataContext = DataContext; // a ContextMenu is outside the window's tree
        menu.PlacementTarget = SettingsButton;
        menu.IsOpen = true;
    }
}
