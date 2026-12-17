using Avalonia.Controls;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Stingray.Password.Data;

namespace Stingray.Password.Desktop;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args) =>
        AppBuilder.Configure<App>().UsePlatformDetect()
            .StartWithClassicDesktopLifetime(args);
}

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = CreateWindow();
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
            Console.Error.WriteLine(exception);
            return new Window
            {
                Title = "Stingray Password",
                Width = 480,
                Height = 120,
                Content = "Unable to load application resources. Please reinstall Stingray Password."
            };
        }
    }
}
