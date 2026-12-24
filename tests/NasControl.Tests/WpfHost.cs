using System.Windows;
using System.Windows.Threading;

namespace NasControl.Tests;

/// <summary>One STA thread with the styles of the app; WPF allows a single Application per process.</summary>
internal static class WpfHost
{
    private static readonly Lazy<Dispatcher> Ui = new(() =>
    {
        var ready = new TaskCompletionSource<Dispatcher>();
        var thread = new Thread(() =>
        {
            try
            {
                // A plain Application: the real App would load the user's configuration.
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                app.Resources.MergedDictionaries.Add(new ResourceDictionary
                {
                    Source = new Uri("pack://application:,,,/NasControl;component/Views/Styles.xaml"),
                });
                ready.SetResult(app.Dispatcher);
            }
            catch (Exception ex)
            {
                ready.SetException(ex);
                return;
            }
            Dispatcher.Run();
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return ready.Task.GetAwaiter().GetResult();
    });

    public static void Run(Action test) => Ui.Value.Invoke(test);
}
