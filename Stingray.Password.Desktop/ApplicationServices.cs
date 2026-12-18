using System.Diagnostics;
using Serilog;

namespace Stingray.Password.Desktop;

internal static class ApplicationServices
{
    internal const string Name = "Stingray Password";
    internal const string Repository = "https://github.com/GregFinzer/Stingray-Password";
    internal static string Version => typeof(ApplicationServices).Assembly.GetName().Version?.ToString() ?? "Unknown";
    internal static string LogDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StingrayPassword", "Logs");

    internal static void ConfigureLogging()
    {
        Directory.CreateDirectory(LogDirectory);
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.Console()
            .WriteTo.File(Path.Combine(LogDirectory, "password-.log"), rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 5)
            .CreateLogger();
    }

    internal static string LatestLog() =>
        new DirectoryInfo(LogDirectory).GetFiles("password-*.log")
            .OrderByDescending(file => file.LastWriteTimeUtc).FirstOrDefault()?.FullName
            ?? throw new FileNotFoundException();

    internal static void Open(string target)
    {
        Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
    }

    internal static void OpenLogs()
    {
        Directory.CreateDirectory(LogDirectory);
        if (OperatingSystem.IsWindows())
            Open(LogDirectory);
        else
            Process.Start(new ProcessStartInfo(OperatingSystem.IsMacOS() ? "open" : "xdg-open")
            {
                ArgumentList = { LogDirectory },
                UseShellExecute = false
            });
    }
}
