using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Serilog;
using Stingray.Password.Data;

namespace Stingray.Password.Desktop;

internal static class Program
{
    internal static Incident? LoggingError { get; private set; }

    [STAThread]
    public static void Main(string[] args)
    {
        Diagnostics.Uptime.Restart();
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is not Exception error) return;
            if (args.IsTerminating) Diagnostics.LogFatalOnce(error, "Unhandled application exception");
            else Diagnostics.Capture(error, "Unhandled application exception");
        };
        try
        {
            IdeConsole.Show();
            try { ApplicationServices.ConfigureLogging(); }
            catch (Exception error)
            {
                if (IdeConsole.Enabled)
                    Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateLogger();
                LoggingError = Diagnostics.Capture(error, "Configuring file logging");
            }
            Diagnostics.Record($"Starting {ApplicationServices.Name} {ApplicationServices.Version}");
            AppBuilder.Configure<App>().UsePlatformDetect().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception error)
        {
            Diagnostics.LogFatalOnce(error, "Application startup or lifetime");
            throw;
        }
        finally
        {
            Diagnostics.Record("Application shutdown");
            Log.CloseAndFlush();
        }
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
                // Unknown dispatcher failures are unsafe to resume. Leave Handled false.
                Diagnostics.LogFatalOnce(args.Exception, "Unhandled UI exception");
            };
            TaskScheduler.UnobservedTaskException += (_, args) =>
            {
                var incident = Diagnostics.Capture(args.Exception, "Unobserved task");
                Dispatcher.UIThread.Post(async () =>
                {
                    if (desktop.MainWindow is MainWindow { IsVisible: true } window)
                        await window.ShowErrorAsync(incident);
                });
                args.SetObserved();
            };
            desktop.MainWindow = CreateWindow();
            if (Program.LoggingError is { } loggingError && desktop.MainWindow is MainWindow window)
                window.Opened += async (_, _) => await window.ShowErrorAsync(loggingError);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static Window CreateWindow()
    {
        try
        {
            Diagnostics.Record("Loading dictionaries");
            _ = EnglishDictionary.Contains("apple");
            return new MainWindow();
        }
        catch (Exception exception)
        {
            var incident = Diagnostics.Capture(exception, "Loading application resources", fatal: true);
            var fallback = new Window
            {
                Title = ApplicationServices.Name,
                Width = 480,
                Height = 120,
                Content = "Unable to load application resources. Please reinstall Stingray Password."
            };
            fallback.Opened += async (_, _) =>
            {
                await ErrorDialog.ShowAsync(fallback, incident);
                fallback.Close();
            };
            return fallback;
        }
    }
}
