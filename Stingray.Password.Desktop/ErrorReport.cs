using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.OpenGL;
using Avalonia.Rendering.Composition;

namespace Stingray.Password.Desktop;

internal static partial class ErrorReport
{
    private const string Unknown = "Unknown";
    private static string _renderer = "Skia (graphics API unknown)";
    private static string _gpu = Unknown;
    private static string _driver = Unknown;

    // Probe after opening, never wait for a render thread while reporting a failure.
    internal static async Task DetectGraphicsAsync(Window window)
    {
        try
        {
            var compositor = ElementComposition.GetElementVisual(window)?.Compositor;
            if (compositor == null) return;
            if (await compositor.TryGetRenderInterfaceFeature(typeof(IGlContext)) is IGlContext gl)
            {
                _renderer = "Skia / OpenGL";
                _gpu = gl.GlInterface.Renderer ?? Unknown;
                _driver = gl.GlInterface.Version ?? Unknown;
            }
            else if (await compositor.TryGetRenderInterfaceFeature(typeof(IOpenGlTextureSharingRenderInterfaceContextFeature)) != null)
                _renderer = "Skia / OpenGL";
            else if (await compositor.TryGetCompositionGpuInterop() != null)
                _renderer = "Skia / GPU";
        }
        catch (Exception) { Diagnostics.Record("Graphics information unavailable", Serilog.Events.LogEventLevel.Warning); }
    }

    private static string Read(Func<string?> get)
    {
        try { return get() is { Length: > 0 } value ? value : Unknown; }
        catch (Exception) { return Unknown; }
    }

    private static string Installation()
    {
        if (File.Exists("/.flatpak-info") || Environment.GetEnvironmentVariable("FLATPAK_ID") != null) return "Flatpak";
        if (Environment.GetEnvironmentVariable("APPIMAGE") != null) return "AppImage";
        if (Environment.GetEnvironmentVariable("SNAP") != null) return "Snap";
        if (OperatingSystem.IsMacOS() && AppContext.BaseDirectory.Contains(".app/Contents/")) return "macOS app";
        return typeof(ErrorReport).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == "InstallationType")?.Value ?? "Portable / unpackaged";
    }

    private static string LinuxInfo()
    {
        if (!OperatingSystem.IsLinux()) return "";
        var distro = Read(() => File.ReadLines("/etc/os-release")
            .FirstOrDefault(line => line.StartsWith("PRETTY_NAME=", StringComparison.Ordinal))?[12..].Trim('"'));
        return $"""
            Linux Distribution: {distro}
            Linux Kernel: {Environment.OSVersion.Version}
            Desktop Environment: {SessionValue("XDG_CURRENT_DESKTOP")}
            Display Server: {SessionValue("XDG_SESSION_TYPE")}

            """;
    }

    private static string SessionValue(string key) =>
        Environment.GetEnvironmentVariable(key) is { } value && SessionPattern().IsMatch(value) ? value : Unknown;

    [GeneratedRegex(@"\A[a-zA-Z0-9:._-]{1,64}\z")]
    private static partial Regex SessionPattern();

    internal static string Build(Incident incident, Window? window)
    {
        var assembly = typeof(ErrorReport).Assembly;
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? ApplicationServices.Version;
        var sha = Regex.Match(version, @"[+.](?<sha>[a-fA-F0-9]{40,64})\z");
        var screen = Read(() => window?.Screens.ScreenFromWindow(window) is { } s
            ? $"{s.Bounds.Width}x{s.Bounds.Height}" : null);
        return $"""
            ## Application Information
            ~~~text
            Application Name: {ApplicationServices.Name}
            Application Version: {version.Split('+')[0]}
            Assembly Version: {ApplicationServices.Version}
            Git Commit SHA: {(sha.Success ? sha.Groups["sha"].Value : Unknown)}
            Build Configuration: {assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration ?? Unknown}
            Installation Type: {Read(Installation)}
            Deployment Type: {(AppContext.GetData("FX_DEPS_FILE") is string { Length: > 0 } ? "Framework-dependent" : "Self-contained")}
            Application Uptime: {incident.Uptime:c}
            ~~~

            ## Environment
            ~~~text
            Operating system: {RuntimeInformation.OSDescription}
            Operating system version: {Environment.OSVersion.VersionString}
            {LinuxInfo()}OS Architecture: {RuntimeInformation.OSArchitecture}
            Process Architecture: {RuntimeInformation.ProcessArchitecture}
            .NET Runtime: {RuntimeInformation.FrameworkDescription}
            Avalonia Version: {typeof(Application).Assembly.GetName().Version}
            Windowing Backend: {Read(() => window?.PlatformImpl?.GetType().FullName)}
            Rendering Backend: {_renderer}
            Graphics Card: {_gpu}
            Graphics API / Driver Version: {_driver}
            Culture: {CultureInfo.CurrentCulture.Name}
            UI Culture: {CultureInfo.CurrentUICulture.Name}
            Time Zone: {Read(() => TimeZoneInfo.Local.Id)}
            Logical Processors: {Environment.ProcessorCount}
            Managed Memory Available (bytes): {Read(() => GC.GetGCMemoryInfo().TotalAvailableMemoryBytes.ToString())}
            Working Set (bytes): {Read(() => Environment.WorkingSet.ToString())}
            Theme: {Read(() => window?.ActualThemeVariant.ToString())}
            Screen Resolution: {screen}
            Display Scaling: {Read(() => window?.RenderScaling.ToString("P0"))}
            ~~~

            ## Execution Context
            ~~~text
            Timestamp UTC: {incident.Timestamp:O}
            Correlation ID: {incident.Id}
            Active Window: {window?.GetType().Name ?? Unknown}
            Active View Model: {window?.DataContext?.GetType().Name ?? Unknown}
            Current Operation: {incident.Operation}
            Managed Thread ID: {incident.ThreadId}
            Is UI Thread: {incident.IsUiThread}
            Fatal Exception: {incident.Fatal}
            ~~~

            ## Exception
            ~~~text
            {incident.Details}
            ~~~

            ## Recent Application Activity (UTC)
            ~~~text
            {incident.Activity}
            ~~~

            ## Recent Application Logs (UTC)
            ~~~text
            {incident.Logs}
            ~~~
            """;
    }

    internal static string WithDescription(string details, string? doing, string? expected, string frequency) =>
        $"""
        # Application Error Report

        ## User Description
        ~~~text
        What were you doing: {Redact(doing)}
        What did you expect: {Redact(expected)}
        Reproducibility: {frequency}
        ~~~

        {details}
        """;

    private static string Redact(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return "";
        string value = input.Replace("~~~", "---");
        if (Environment.UserName.Length > 1)
            value = value.Replace(Environment.UserName, "[user]", StringComparison.OrdinalIgnoreCase);
        return Sensitive().Replace(value, "[redacted]");
    }

    [GeneratedRegex(@"(?im)\b(password|passwd|pwd|secret|token|api[ _-]?key|access[ _-]?token|refresh[ _-]?token|client[ _-]?secret|connection[ _-]?string|authorization|bearer|user[ _-]?(name|id)|server|data source)\b\s*(?:[""']?\s*[:=]|\bis\b|\bbearer\b).*|\bbearer\s+.*|(?:[a-z]:\\|/|\\\\|https?://).*|\S+@\S+|\b(?:gh[pousr]_|github_pat_|sk-)\S+")]
    private static partial Regex Sensitive();
}
