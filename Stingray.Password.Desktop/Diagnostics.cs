using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using Avalonia.Threading;
using Serilog;
using Serilog.Events;

namespace Stingray.Password.Desktop;

// Only fixed application event names belong here. Never record control values or paths.
internal static class Diagnostics
{
    internal static readonly Stopwatch Uptime = Stopwatch.StartNew();
    private static readonly Queue<string> Activity = new();
    private static readonly Queue<string> Logs = new();

    // A terminating UI exception can pass through the dispatcher, Main, and AppDomain.
    private static readonly ConditionalWeakTable<Exception, object> FatalErrors = new();

    internal static void LogFatalOnce(Exception error, string operation)
    {
        if (FatalErrors.TryAdd(error, new object()))
            Capture(error, operation, fatal: true);
    }

    internal static void Record(string operation, LogEventLevel level = LogEventLevel.Information, bool activity = true)
    {
        lock (Logs)
        {
            string entry = $"{DateTimeOffset.UtcNow:HH:mm:ss.fff} [{level}] {operation}";
            if (activity)
            {
                if (Activity.Count == 100) Activity.Dequeue();
                Activity.Enqueue(entry);
            }
            if (Logs.Count == 200) Logs.Dequeue();
            Logs.Enqueue(entry);
        }
        Log.Write(level, "{Operation}", operation);
    }

    internal static Incident Capture(Exception error, string operation, bool fatal = false)
    {
        var timestamp = DateTimeOffset.UtcNow;
        var elapsed = Uptime.Elapsed;
        var id = Guid.NewGuid();
        var level = fatal ? LogEventLevel.Fatal : LogEventLevel.Error;
        Record($"{operation} failed ({error.GetType().Name}, {id})", level);
        string details;
        try { details = Describe(error); }
        catch { details = error.GetType().Name + " (exception details unavailable)"; }
        Log.Write(level, "Incident {CorrelationId} {Details}", id, details);
        lock (Logs)
        {
            return new Incident(id, timestamp, elapsed, Environment.CurrentManagedThreadId,
                Dispatcher.UIThread.CheckAccess(), operation, fatal, details,
                string.Join('\n', Activity), string.Join('\n', Logs));
        }
    }

    private static string Describe(Exception root)
    {
        var text = new StringBuilder();
        var pending = new Stack<Exception>();
        var seen = new HashSet<Exception>(ReferenceEqualityComparer.Instance);
        pending.Push(root);
        while (pending.TryPop(out var error) && seen.Count < 64)
        {
            if (!seen.Add(error)) continue;
            // A password can be an arbitrary string, including an entire exception message.
            string message = error.Message switch
            {
                var known when known is "Clipboard unavailable." or "Expected a settings object." => known,
                var value when value == new NullReferenceException().Message ||
                    value == new InvalidOperationException().Message ||
                    value == new IndexOutOfRangeException().Message ||
                    value == new DivideByZeroException().Message => value,
                _ when error is System.Text.Json.JsonException => "Invalid JSON (details redacted)",
                _ when error is UnauthorizedAccessException => "Access denied (details redacted)",
                _ => "[redacted]"
            };
            var trace = new StackTrace(error, true);
            var assembly = trace.GetFrame(0)?.GetMethod()?.Module.Assembly.GetName().Name;
            text.AppendLine($"{(error == root ? "Exception" : "Inner exception")} type: {error.GetType().FullName}");
            text.AppendLine($"Exception Message: {message}");
            text.AppendLine($"HResult: 0x{error.HResult:X8}");
            text.AppendLine($"Source: {(error.Source == assembly ? assembly ?? "Unknown" : "[redacted]")}");
            text.AppendLine($"Exception Data: {error.Data.Count} entries (keys and values redacted)");
            if (error is System.Text.Json.JsonException json)
                text.AppendLine($"JSON line: {json.LineNumber}, byte: {json.BytePositionInLine}");
            text.AppendLine("Stack Trace:");
            foreach (var frame in trace.GetFrames())
            {
                var method = frame.GetMethod();
                text.Append($"   at {method?.DeclaringType?.FullName}.{method?.Name}");
                if (frame.GetFileName() is { } path)
                    text.Append($" in {path.Replace('\\', '/').Split('/')[^1]}:line {frame.GetFileLineNumber()}");
                text.AppendLine();
            }
            if (error is AggregateException group)
                foreach (var child in group.InnerExceptions.Reverse()) pending.Push(child);
            else if (error.InnerException is { } inner) pending.Push(inner);
        }
        if (pending.Count > 0) text.AppendLine("Additional exceptions omitted.");
        return text.ToString();
    }
}

internal sealed record Incident(Guid Id, DateTimeOffset Timestamp, TimeSpan Uptime, int ThreadId,
    bool IsUiThread, string Operation, bool Fatal, string Details, string Activity, string Logs);
