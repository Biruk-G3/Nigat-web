using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Runtime.InteropServices;

namespace Nigat.Services;

public sealed record ListeningPortEntry(
    int Port,
    string LocalAddress,
    int ProcessId,
    string ProcessName,
    bool IsCommonDevPort);

/// <summary>
/// Inspects active listening TCP ports and owning process names/PIDs via Win32 GetExtendedTcpTable,
/// and safely terminates user-selected localhost dev processes.
/// </summary>
public sealed class PortWatcherService
{
    private static readonly HashSet<int> CommonDevPorts =
    [
        80, 443, 1433, 3000, 3001, 3306, 4000, 4200, 4321,
        5000, 5001, 5173, 5174, 5432, 6379, 7000, 8000, 8080, 8081, 8888, 9000, 27017
    ];

    public static bool IsDevPort(int port) => CommonDevPorts.Contains(port);

    public IReadOnlyList<ListeningPortEntry> GetListeningPorts()
    {
        var results = new List<ListeningPortEntry>();
        var processNames = new Dictionary<int, string>();

        try
        {
            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    processNames[p.Id] = p.ProcessName;
                }
                catch
                {
                }
                finally
                {
                    p.Dispose();
                }
            }

            foreach (var row in ReadTcpListenersIpV4())
            {
                string procName = processNames.TryGetValue(row.OwningPid, out string? name)
                    ? name
                    : $"PID {row.OwningPid}";
                results.Add(new ListeningPortEntry(
                    row.Port,
                    row.Address,
                    row.OwningPid,
                    procName,
                    IsDevPort(row.Port)));
            }
        }
        catch
        {
        }

        results.Sort((a, b) =>
        {
            int devCmp = b.IsCommonDevPort.CompareTo(a.IsCommonDevPort);
            return devCmp != 0 ? devCmp : a.Port.CompareTo(b.Port);
        });
        return results;
    }

    public bool TryKillProcess(int pid, out string message)
    {
        if (pid <= 4 || pid == Environment.ProcessId)
        {
            message = "Protected system or Nigat process cannot be terminated.";
            return false;
        }

        try
        {
            using Process proc = Process.GetProcessById(pid);
            string name = proc.ProcessName;
            proc.Kill(entireProcessTree: true);
            message = $"Stopped {name} (PID {pid})";
            return true;
        }
        catch (Exception ex)
        {
            message = $"Unable to stop PID {pid}: {ex.Message}";
            return false;
        }
    }

    private static List<(int Port, string Address, int OwningPid)> ReadTcpListenersIpV4()
    {
        var list = new List<(int, string, int)>();
        int bufferSize = 0;
        const int afInet = 2;
        const int tcpTableOwnerPidListener = 3;

        GetExtendedTcpTable(IntPtr.Zero, ref bufferSize, true, afInet, tcpTableOwnerPidListener, 0);
        if (bufferSize <= 0)
        {
            return list;
        }

        IntPtr ptr = Marshal.AllocHGlobal(bufferSize);
        try
        {
            int ret = GetExtendedTcpTable(ptr, ref bufferSize, true, afInet, tcpTableOwnerPidListener, 0);
            if (ret != 0)
            {
                return list;
            }

            int numEntries = Marshal.ReadInt32(ptr);
            IntPtr rowPtr = ptr + 4;
            int rowSize = Marshal.SizeOf<MibTcpRowOwnerPid>();

            var seen = new HashSet<(int, int)>();
            for (int i = 0; i < numEntries; i++)
            {
                MibTcpRowOwnerPid row = Marshal.PtrToStructure<MibTcpRowOwnerPid>(rowPtr);
                int port = IPAddress.NetworkToHostOrder((short)row.LocalPort) & 0xFFFF;
                var ip = new IPAddress(row.LocalAddr).ToString();
                int pid = (int)row.OwningPid;

                if (port > 0 && seen.Add((port, pid)))
                {
                    list.Add((port, ip, pid));
                }

                rowPtr += rowSize;
            }
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }

        return list;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MibTcpRowOwnerPid
    {
        public uint State;
        public uint LocalAddr;
        public uint LocalPort;
        public uint RemoteAddr;
        public uint RemotePort;
        public uint OwningPid;
    }

    [DllImport("iphlpapi.dll", SetLastError = true)]
    private static extern int GetExtendedTcpTable(
        IntPtr pTcpTable,
        ref int dwOutBufLen,
        [MarshalAs(UnmanagedType.Bool)] bool sort,
        int ipVersion,
        int tblClass,
        uint reserved);
}
