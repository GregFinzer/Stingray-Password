using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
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

    internal static string ErrorDetails(Exception exception) =>
        $"{Name}{Environment.NewLine}Version: {Version}{Environment.NewLine}" +
        $"Operating system: {RuntimeInformation.OSDescription}{Environment.NewLine}" +
        $"Operating system version: {Environment.OSVersion.VersionString}{Environment.NewLine}" +
        $"Culture: {CultureInfo.CurrentCulture.Name}{Environment.NewLine}" +
        $"Exception type: {exception.GetType().FullName}{Environment.NewLine}{Environment.NewLine}{exception}";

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
