using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Stingray.Password.Desktop;

internal static class IdeConsole
{
    internal static bool Enabled { get; } = IsIdeLaunch();

    private static bool IsIdeLaunch()
    {
        // Check the launch ancestry as well, so Run Without Debugging works.
        if (OperatingSystem.IsWindows())
        {
            var processes = WindowsParents();
            int pid = Environment.ProcessId;
            var visited = new HashSet<int>();
            while (visited.Add(pid) && processes.TryGetValue(pid, out var entry))
            {
                if (IsIdeName(entry.Name)) return true;
                pid = entry.Parent;
            }
        }
        else
        {
            int pid = Environment.ProcessId;
            var visited = new HashSet<int>();
            while (pid > 1 && visited.Add(pid))
            {
                var entry = UnixParent(pid);
                if (entry == null) break;
                if (IsIdeName(entry.Value.Name)) return true;
                pid = entry.Value.Parent;
            }
        }
        return false;
    }

    internal static bool IsIdeName(string name)
    {
        string file = Path.GetFileNameWithoutExtension(name);
        return file.Equals("rider", StringComparison.OrdinalIgnoreCase) ||
               file.Equals("rider64", StringComparison.OrdinalIgnoreCase) ||
               file.Equals("devenv", StringComparison.OrdinalIgnoreCase);
    }

    internal static void Show()
    {
        if (!Enabled || !OperatingSystem.IsWindows() || GetConsoleWindow() != IntPtr.Zero) return;
        if (!AttachConsole(uint.MaxValue)) AllocConsole();
    }

    private static (string Name, int Parent)? UnixParent(int pid)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo("ps")
            {
                ArgumentList = { "-p", pid.ToString(), "-o", "ppid=", "-o", "comm=" },
                RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true
            });
            if (process == null) return null;
            string line = process.StandardOutput.ReadToEnd().Trim();
            process.WaitForExit();
            var parts = line.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries);
            return parts.Length == 2 && int.TryParse(parts[0], out int parent)
                ? (parts[1], parent) : null;
        }
        catch (Exception) { return null; }
    }

    private static Dictionary<int, (string Name, int Parent)> WindowsParents()
    {
        var result = new Dictionary<int, (string, int)>();
        IntPtr snapshot = CreateToolhelp32Snapshot(2, 0);
        if (snapshot == new IntPtr(-1)) return result;
        try
        {
            var entry = new ProcessEntry { Size = (uint)Marshal.SizeOf<ProcessEntry>() };
            if (Process32First(snapshot, ref entry))
                do { result[(int)entry.ProcessId] = (entry.Executable, (int)entry.ParentId); }
                while (Process32Next(snapshot, ref entry));
        }
        finally { CloseHandle(snapshot); }
        return result;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ProcessEntry
    {
        public uint Size, Usage, ProcessId;
        public UIntPtr DefaultHeapId;
        public uint ModuleId, Threads, ParentId;
        public int BasePriority;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Executable;
    }

    [DllImport("kernel32.dll")] private static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint pid);
    [DllImport("kernel32.dll", EntryPoint = "Process32FirstW", CharSet = CharSet.Unicode)]
    private static extern bool Process32First(IntPtr snapshot, ref ProcessEntry entry);
    [DllImport("kernel32.dll", EntryPoint = "Process32NextW", CharSet = CharSet.Unicode)]
    private static extern bool Process32Next(IntPtr snapshot, ref ProcessEntry entry);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll")] private static extern IntPtr GetConsoleWindow();
    [DllImport("kernel32.dll")] private static extern bool AttachConsole(uint pid);
    [DllImport("kernel32.dll")] private static extern bool AllocConsole();
}
