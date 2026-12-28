using System.Windows;
using NasControl.Localization;
using NasControl.Models;
using NasControl.Services;
using NasControl.Services.Synology;
using NasControl.ViewModels;
using NasControl.Views;

namespace NasControl;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show(args.Exception.Message, L.UnexpectedError, MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };
        base.OnStartup(e);

        AppConfig config;
        Func<string>? warning = null;
        try
        {
            config = ConfigStore.Load(out var broken);
            if (broken is not null)
                warning = () => L.ConfigBroken(broken);
        }
        catch (Exception ex)
        {
            config = new AppConfig();
            warning = () => L.ConfigLoadFailed(ex.Message);
        }
        L.Current = L.Resolve(config.Language);
        ThemeManager.Start(config.Theme);

        var window = new MainWindow();
        var viewModel = new MainViewModel(config, new Dialogs(window), new SynologyShutdown());
        window.DataContext = viewModel;
        window.Closed += (_, _) => viewModel.Dispose();
        WindowPlacement.Attach(window, config.Stations.Count);
        MainWindow = window;
        window.Show();
        if (warning is not null)
            MessageDialog.Inform(window, L.WarningCaption, warning());
        viewModel.Start();
    }
}
