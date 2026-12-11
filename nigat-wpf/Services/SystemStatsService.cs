using System;
using System.IO;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;

namespace Nigat.Services;

public sealed record SystemStatsSnapshot(
    int CpuUsagePercent,
    int RamUsedGb,
    int RamTotalGb,
    int DiskFreeGb,
    int DiskTotalGb,
    double NetworkDownKbps,
    double NetworkUpKbps);

/// <summary>
/// Monitors real-time Windows CPU %, physical RAM usage, system drive free space,
/// and live network throughput (KB/s) using Win32 kernel32 + NetworkInterface APIs.
/// </summary>
public sealed class SystemStatsService
{
    private ulong _prevIdle;
    private ulong _prevKernel;
    private ulong _prevUser;
    private bool _hasCpuBaseline;

    private long _prevBytesReceived;
    private long _prevBytesSent;
    private DateTime _prevNetTimestampUtc;
    private bool _hasNetBaseline;

    public SystemStatsSnapshot Current { get; private set; } = new(0, 0, 16, 0, 512, 0.0, 0.0);

    public SystemStatsService()
    {
        if (OperatingSystem.IsWindows() &&
            GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user))
        {
            _prevIdle = ToUInt64(idle);
            _prevKernel = ToUInt64(kernel);
            _prevUser = ToUInt64(user);
            _hasCpuBaseline = true;
        }

        (long rx, long tx) = ReadTotalNetworkBytes();
        _prevBytesReceived = rx;
        _prevBytesSent = tx;
        _prevNetTimestampUtc = DateTime.UtcNow;
        _hasNetBaseline = true;
    }

    public SystemStatsSnapshot Refresh()
    {
        int cpu = ReadCpuUsagePercent();
        (int ramUsed, int ramTotal) = ReadMemoryUsageGb();
        (int diskFree, int diskTotal) = ReadSystemDiskGb();
        (double downKbps, double upKbps) = ReadNetworkThroughputKbps();

        Current = new SystemStatsSnapshot(cpu, ramUsed, ramTotal, diskFree, diskTotal, downKbps, upKbps);
        return Current;
    }

    private int ReadCpuUsagePercent()
    {
        if (!OperatingSystem.IsWindows() ||
            !GetSystemTimes(out FILETIME idleFt, out FILETIME kernelFt, out FILETIME userFt))
        {
            return 0;
        }

        ulong idle = ToUInt64(idleFt);
        ulong kernel = ToUInt64(kernelFt);
        ulong user = ToUInt64(userFt);

        if (!_hasCpuBaseline)
        {
            _prevIdle = idle;
            _prevKernel = kernel;
            _prevUser = user;
            _hasCpuBaseline = true;
            return 0;
        }

        ulong deltaIdle = idle >= _prevIdle ? idle - _prevIdle : 0;
        ulong deltaKernel = kernel >= _prevKernel ? kernel - _prevKernel : 0;
        ulong deltaUser = user >= _prevUser ? user - _prevUser : 0;

        _prevIdle = idle;
        _prevKernel = kernel;
        _prevUser = user;

        ulong totalSystem = deltaKernel + deltaUser;
        if (totalSystem == 0)
        {
            return Current.CpuUsagePercent;
        }

        ulong busy = totalSystem >= deltaIdle ? totalSystem - deltaIdle : 0;
        double percent = (double)busy * 100.0 / totalSystem;
        return Math.Clamp((int)Math.Round(percent), 0, 100);
    }

    private (double DownKbps, double UpKbps) ReadNetworkThroughputKbps()
    {
        try
        {
            DateTime now = DateTime.UtcNow;
            (long rx, long tx) = ReadTotalNetworkBytes();

            if (!_hasNetBaseline)
            {
                _prevBytesReceived = rx;
                _prevBytesSent = tx;
                _prevNetTimestampUtc = now;
                _hasNetBaseline = true;
                return (0.0, 0.0);
            }

            double sec = Math.Max(0.25, (now - _prevNetTimestampUtc).TotalSeconds);
            long deltaRx = Math.Max(0, rx - _prevBytesReceived);
            long deltaTx = Math.Max(0, tx - _prevBytesSent);

            _prevBytesReceived = rx;
            _prevBytesSent = tx;
            _prevNetTimestampUtc = now;

            return (Math.Round(deltaRx / 1024.0 / sec, 1), Math.Round(deltaTx / 1024.0 / sec, 1));
        }
        catch
        {
            return (0.0, 0.0);
        }
    }

    private static (long Rx, long Tx) ReadTotalNetworkBytes()
    {
        long totalRx = 0;
        long totalTx = 0;

        try
        {
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up ||
                    ni.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                {
                    continue;
                }

                IPInterfaceStatistics stats = ni.GetIPStatistics();
                totalRx += stats.BytesReceived;
                totalTx += stats.BytesSent;
            }
        }
        catch
        {
        }

        return (totalRx, totalTx);
    }

    private static (int UsedGb, int TotalGb) ReadMemoryUsageGb()
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                var mem = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
                if (GlobalMemoryStatusEx(ref mem) && mem.ullTotalPhys > 0)
                {
                    const double bytesPerGb = 1024.0 * 1024.0 * 1024.0;
                    int totalGb = Math.Max(1, (int)Math.Round(mem.ullTotalPhys / bytesPerGb));
                    ulong usedBytes = mem.ullTotalPhys >= mem.ullAvailPhys
                        ? mem.ullTotalPhys - mem.ullAvailPhys
                        : 0;
                    int usedGb = Math.Clamp((int)Math.Round(usedBytes / bytesPerGb), 0, totalGb);
                    return (usedGb, totalGb);
                }
            }
        }
        catch
        {
        }

        return (8, 16);
    }

    private static (int FreeGb, int TotalGb) ReadSystemDiskGb()
    {
        try
        {
            string root = Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\";
            var drive = new DriveInfo(root);
            if (drive.IsReady && drive.TotalSize > 0)
            {
                const double bytesPerGb = 1024.0 * 1024.0 * 1024.0;
                int totalGb = Math.Max(1, (int)Math.Round(drive.TotalSize / bytesPerGb));
                int freeGb = Math.Max(0, (int)Math.Round(drive.AvailableFreeSpace / bytesPerGb));
                return (freeGb, totalGb);
            }
        }
        catch
        {
        }

        return (240, 512);
    }

    private static ulong ToUInt64(FILETIME ft) =>
        ((ulong)(uint)ft.dwHighDateTime << 32) | (uint)ft.dwLowDateTime;

    [StructLayout(LayoutKind.Sequential)]
    private struct FILETIME
    {
        public int dwLowDateTime;
        public int dwHighDateTime;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(
        out FILETIME lpIdleTime,
        out FILETIME lpKernelTime,
        out FILETIME lpUserTime);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);
}
