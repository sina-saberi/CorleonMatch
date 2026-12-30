using System.Diagnostics;
using System.Runtime.InteropServices;
using CorleonMatch.Application.Settings.Monitoring;

namespace CorleonMatch.Infrastructure.Monitoring;

internal static class SystemMeasurements
{
    internal static SystemMonitoring Read(string directory)
    {
        using var process = Process.GetCurrentProcess();
        var (used, total, scope) = ReadMemory();
        var (available, capacity) = ReadDisk(directory);
        return new(process.WorkingSet64, used, total, scope,
            Math.Max(0, (long)(DateTime.UtcNow - process.StartTime.ToUniversalTime()).TotalSeconds), available, capacity);
    }

    private static (long?, long?, string) ReadMemory()
    {
        if (OperatingSystem.IsLinux())
        {
            if (ReadNumber("/sys/fs/cgroup/memory.max") is > 0 and var maximum &&
                ReadNumber("/sys/fs/cgroup/memory.current") is { } current)
                return (current, maximum, "container");
            try
            {
                var values = File.ReadLines("/proc/meminfo").Take(10).Select(line => line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                    .Where(parts => parts.Length > 1).ToDictionary(parts => parts[0], parts => long.Parse(parts[1]) * 1024);
                if (values.TryGetValue("MemTotal:", out var total) && values.TryGetValue("MemAvailable:", out var available))
                    return (total - available, total, "host");
            }
            catch (IOException) { }
        }
        else if (OperatingSystem.IsWindows())
        {
            var status = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
            if (GlobalMemoryStatusEx(ref status))
                return ((long)(status.TotalPhysical - status.AvailablePhysical), (long)status.TotalPhysical, "host");
        }
        return (null, null, "unavailable");
    }

    private static long? ReadNumber(string path)
    {
        try { return long.TryParse(File.ReadAllText(path), out var value) ? value : null; }
        catch (IOException) { return null; }
    }

    private static (long?, long?) ReadDisk(string directory)
    {
        try
        {
            var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            var fullPath = Path.TrimEndingDirectorySeparator(directory) + Path.DirectorySeparatorChar;
            var drive = DriveInfo.GetDrives().Where(item => fullPath.StartsWith(item.Name, comparison) &&
                (Path.EndsInDirectorySeparator(item.Name) || fullPath.Length == item.Name.Length ||
                    fullPath[item.Name.Length] == Path.DirectorySeparatorChar)).MaxBy(item => item.Name.Length);
            return drive is { IsReady: true } ? (drive.AvailableFreeSpace, drive.TotalSize) : (null, null);
        }
        catch (IOException) { return (null, null); }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatus
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
}
