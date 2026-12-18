using Avalonia.Controls;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Serilog;
using Stingray.Password.Data;

namespace Stingray.Password.Desktop;

internal static class Program
{
    internal static Exception? LoggingError { get; private set; }

    [STAThread]
    public static void Main(string[] args)
    {
        try
        {
            try { ApplicationServices.ConfigureLogging(); }
            catch (Exception error)
            {
                LoggingError = error;
                Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateLogger();
                Log.Error(error, "Could not configure file logging");
            }
            Log.Information("Starting {Application} {Version}", ApplicationServices.Name, ApplicationServices.Version);
            AppBuilder.Configure<App>().UsePlatformDetect()
                .StartWithClassicDesktopLifetime(args);
        }
        catch (Exception error)
        {
            Log.Fatal(error, "Application startup failed");
            Console.Error.WriteLine(error);
            throw;
        }
        finally { Log.CloseAndFlush(); }
    }
}

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            Dispatcher.UIThread.UnhandledException += (_, args) =>
            {
                Log.Error(args.Exception, "Unhandled UI exception");
                if (desktop.MainWindow is MainWindow window)
                {
                    args.Handled = true;
                    window.ReportError(args.Exception);
                }
            };
            TaskScheduler.UnobservedTaskException += (_, args) =>
            {
                Log.Error(args.Exception, "Unobserved task exception");
                Dispatcher.UIThread.Post(() =>
                {
                    if (desktop.MainWindow is MainWindow window) window.ReportError(args.Exception);
                });
                args.SetObserved();
            };
            desktop.MainWindow = CreateWindow();
            if (Program.LoggingError is { } loggingError && desktop.MainWindow is MainWindow window)
                window.Opened += (_, _) => window.ReportError(loggingError);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static Window CreateWindow()
    {
        try
        {
            _ = EnglishDictionary.Contains("apple");
            return new MainWindow();
        }
        catch (Exception exception)
        {
            Log.Error(exception, "Could not load application resources");
            var fallback = new Window
            {
                Title = ApplicationServices.Name,
                Width = 480,
                Height = 120,
                Content = "Unable to load application resources. Please reinstall Stingray Password."
            };
            fallback.Opened += async (_, _) =>
            {
                try
                {
                    await new ErrorDialog(exception, target =>
                    {
                        try { ApplicationServices.Open(target); }
                        catch (Exception error) { Log.Error(error, "Could not open link"); }
                    }).ShowDialog(fallback);
                }
                catch (Exception error) { Log.Error(error, "Could not display error dialog"); }
            };
            return fallback;
        }
    }
}
