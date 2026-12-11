using System;

namespace Nigat.Core;

/// <summary>
/// Detects when another application is running fullscreen on Nigat's target monitor
/// so Nigat can step aside cleanly and restore when fullscreen ends.
/// </summary>
internal static class FullscreenDetector
{
    private static readonly string[] ShellDesktopClasses =
    [
        "Progman",
        "WorkerW",
        "Shell_TrayWnd",
        "Shell_SecondaryTrayWnd",
        "Windows.UI.Core.CoreWindow"
    ];

    public static bool IsPrimaryMonitorFullscreen(IntPtr selfHwnd) =>
        IsTargetMonitorFullscreen(selfHwnd, null);

    public static bool IsTargetMonitorFullscreen(IntPtr selfHwnd, string? targetMonitorDeviceName)
    {
        if (Win32Interop.SHQueryUserNotificationState(out Win32Interop.QUERY_USER_NOTIFICATION_STATE state) == 0)
        {
            if (state == Win32Interop.QUERY_USER_NOTIFICATION_STATE.QUNS_BUSY ||
                state == Win32Interop.QUERY_USER_NOTIFICATION_STATE.QUNS_RUNNING_D3D_FULL_SCREEN ||
                state == Win32Interop.QUERY_USER_NOTIFICATION_STATE.QUNS_PRESENTATION_MODE)
            {
                return true;
            }
        }

        IntPtr foregroundHwnd = Win32Interop.GetForegroundWindow();
        if (foregroundHwnd == IntPtr.Zero || foregroundHwnd == selfHwnd)
        {
            return false;
        }

        string className = Win32Interop.GetWindowClassName(foregroundHwnd);
        foreach (string shellClass in ShellDesktopClasses)
        {
            if (string.Equals(className, shellClass, StringComparison.Ordinal))
            {
                return false;
            }
        }

        if (!Win32Interop.GetWindowRect(foregroundHwnd, out Win32Interop.RECT fgRect))
        {
            return false;
        }

        if (!Win32Interop.TryGetMonitorBoundsForWindow(foregroundHwnd, out IntPtr fgMonitor, out Win32Interop.RECT monitorRect))
        {
            return false;
        }

        Win32Interop.MonitorInfoItem targetMonitor = Win32Interop.ResolveTargetMonitor(targetMonitorDeviceName);
        if (fgMonitor != targetMonitor.Handle)
        {
            return false;
        }

        return fgRect.Left <= monitorRect.Left &&
               fgRect.Top <= monitorRect.Top &&
               fgRect.Right >= monitorRect.Right &&
               fgRect.Bottom >= monitorRect.Bottom;
    }
}
