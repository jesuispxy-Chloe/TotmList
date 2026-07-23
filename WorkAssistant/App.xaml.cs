using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace WorkAssistant;

public partial class App : Application
{
    public App()
    {
        DispatcherUnhandledException += App_DispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
        TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;
    }

    private void Application_Startup(object sender, StartupEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(AppPaths.DataFolder);
            var mainWindow = new MainWindow();
            MainWindow = mainWindow;
            mainWindow.Show();

            if (e.Args.Contains("--smoke-new-task", StringComparer.OrdinalIgnoreCase))
            {
                mainWindow.RunNewTaskSmokeTest();
                Shutdown(0);
                Environment.Exit(0);
            }
        }
        catch (Exception ex)
        {
            LogException("Startup", ex);
            MessageBox.Show(
                $"TotmList could not start.\n\n{ex.Message}\n\nLog:\n{LogPath}",
                "TotmList",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    private static void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        LogException("UI", e.Exception);
        MessageBox.Show(
            $"Something went wrong, but the app stayed open.\n\n{e.Exception.Message}\n\nLog:\n{LogPath}",
            "TotmList",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
        e.Handled = true;
    }

    private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            LogException("Unhandled", ex);
        }
    }

    private static void TaskScheduler_UnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        LogException("Background", e.Exception);
        e.SetObserved();
    }

    public static void LogException(string area, Exception exception)
    {
        try
        {
            Directory.CreateDirectory(LogFolder);
            File.AppendAllText(
                AppPaths.ErrorLogPath,
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {area}{Environment.NewLine}{exception}{Environment.NewLine}{Environment.NewLine}");
        }
        catch
        {
            // Last-resort logging must never crash the app.
        }
    }

    private static string LogPath => AppPaths.ErrorLogPath;

    private static string LogFolder => AppPaths.DataFolder;
}
