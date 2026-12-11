using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Nigat.Core;

/// <summary>
/// P/Invoke declarations and Win32 window helpers for Nigat (ንጋት).
/// Phase 2 adds dynamic WS_EX_TRANSPARENT click-through toggling, cursor polling,
/// foreground bounds inspection, and SHQueryUserNotificationState fullscreen checks.
/// </summary>
internal static class Win32Interop
{
    public const int GWL_EXSTYLE = -20;

    // Excludes the window from Alt+Tab and the Windows Taskbar.
    public const int WS_EX_TOOLWINDOW = 0x00000080;

    // Prevents the window from becoming the active foreground window when clicked or shown.
    public const int WS_EX_NOACTIVATE = 0x08000000;

    // Makes the window click-through to windows beneath it.
    public const int WS_EX_TRANSPARENT = 0x00000020;

    // Sent when the cursor is in an inactive window and the user presses a mouse button.
    public const int WM_MOUSEACTIVATE = 0x0021;

    // Sent when display resolution or monitor configuration changes.
    public const int WM_DISPLAYCHANGE = 0x007E;

    // Sent when a registered global hotkey is pressed.
    public const int WM_HOTKEY = 0x0312;

    // Return value for WM_MOUSEACTIVATE: do not activate the window, pass mouse message normally.
    public const int MA_NOACTIVATE = 3;

    public static readonly IntPtr HWND_TOPMOST = new(-1);

    public const uint SWP_NOSIZE = 0x0001;
    public const uint SWP_NOMOVE = 0x0002;
    public const uint SWP_NOACTIVATE = 0x0010;

    public const uint MONITOR_DEFAULTTOPRIMARY = 0x00000001;
    public const uint MONITOR_DEFAULTTONEAREST = 0x00000002;
    private const uint MONITORINFOF_PRIMARY = 0x00000001;
    private const int MDT_EFFECTIVE_DPI = 0;

    public enum QUERY_USER_NOTIFICATION_STATE
    {
        QUNS_NOT_PRESENT = 1,
        QUNS_BUSY = 2,
        QUNS_RUNNING_D3D_FULL_SCREEN = 3,
        QUNS_PRESENTATION_MODE = 4,
        QUNS_ACCEPTS_NOTIFICATIONS = 5,
        QUNS_QUIET_TIME = 6,
        QUNS_APP = 7
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
        public int X;
        public int Y;

        public POINT(int x, int y)
        {
            X = x;
            Y = y;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;

        public int Width => Right - Left;
        public int Height => Bottom - Top;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct MONITORINFOEX
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string szDevice;
    }

    public sealed record MonitorInfoItem(
        IntPtr Handle,
        string DeviceName,
        RECT BoundsPx,
        bool IsPrimary)
    {
        public string ShortName => DeviceName.Replace(@"\\.\", string.Empty, StringComparison.OrdinalIgnoreCase);

        public string DisplayLabel => IsPrimary
            ? $"{ShortName} ({BoundsPx.Width}×{BoundsPx.Height}) · Primary"
            : $"{ShortName} ({BoundsPx.Width}×{BoundsPx.Height})";
    }

    /// <summary>
    /// Applies WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TRANSPARENT on startup.
    /// Starts click-through until the cursor enters the pill bounds.
    /// </summary>
    public static void ApplyNotchWindowStyles(IntPtr hwnd, bool clickThrough = true)
    {
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        long style = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
        style |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;

        if (clickThrough)
        {
            style |= WS_EX_TRANSPARENT;
        }
        else
        {
            style &= ~WS_EX_TRANSPARENT;
        }

        SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(style));
    }

    /// <summary>
    /// Dynamically toggles WS_EX_TRANSPARENT so clicks outside the pill pass straight
    /// through to underlying windows, while clicks inside the pill are handled normally.
    /// </summary>
    public static void SetClickThrough(IntPtr hwnd, bool enabled)
    {
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        long current = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
        long next = enabled ? (current | WS_EX_TRANSPARENT) : (current & ~WS_EX_TRANSPARENT);

        if (next != current)
        {
            SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(next));
        }
    }

    /// <summary>
    /// Toggles WS_EX_NOACTIVATE. Kept enabled by default so hovering or clicking pill buttons
    /// never steals focus, and temporarily disabled only while typing inside a TextBox.
    /// </summary>
    public static void SetNoActivate(IntPtr hwnd, bool enabled)
    {
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        long current = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
        long next = enabled ? (current | WS_EX_NOACTIVATE) : (current & ~WS_EX_NOACTIVATE);

        if (next != current)
        {
            SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(next));
        }
    }

    /// <summary>
    /// Re-asserts HWND_TOPMOST without activating, moving, or flickering the window.
    /// </summary>
    public static void AssertTopmost(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        SetWindowPos(
            hwnd,
            HWND_TOPMOST,
            0,
            0,
            0,
            0,
            SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
    }

    public static bool TryGetCursorPositionPx(out POINT point) => GetCursorPos(out point);

    public static IntPtr GetPrimaryMonitorHandle() =>
        MonitorFromPoint(new POINT(0, 0), MONITOR_DEFAULTTOPRIMARY);

    /// <summary>
    /// Enumerates all active display monitors with device names, pixel bounds, and primary status.
    /// </summary>
    public static System.Collections.Generic.List<MonitorInfoItem> GetMonitors()
    {
        var monitors = new System.Collections.Generic.List<MonitorInfoItem>();
        EnumDisplayMonitors(
            IntPtr.Zero,
            IntPtr.Zero,
            (IntPtr hMonitor, IntPtr hdcMonitor, ref RECT lprcMonitor, IntPtr dwData) =>
            {
                var info = new MONITORINFOEX { cbSize = Marshal.SizeOf<MONITORINFOEX>() };
                if (GetMonitorInfoEx(hMonitor, ref info))
                {
                    monitors.Add(new MonitorInfoItem(
                        hMonitor,
                        info.szDevice,
                        info.rcMonitor,
                        (info.dwFlags & MONITORINFOF_PRIMARY) != 0));
                }

                return true;
            },
            IntPtr.Zero);

        monitors.Sort((a, b) =>
        {
            if (a.IsPrimary != b.IsPrimary)
            {
                return a.IsPrimary ? -1 : 1;
            }
            return string.Compare(a.DeviceName, b.DeviceName, StringComparison.OrdinalIgnoreCase);
        });

        return monitors;
    }

    public static MonitorInfoItem ResolveTargetMonitor(string? monitorDeviceName)
    {
        var monitors = GetMonitors();
        if (!string.IsNullOrWhiteSpace(monitorDeviceName))
        {
            foreach (MonitorInfoItem m in monitors)
            {
                if (string.Equals(m.DeviceName, monitorDeviceName, StringComparison.OrdinalIgnoreCase))
                {
                    return m;
                }
            }
        }

        foreach (MonitorInfoItem m in monitors)
        {
            if (m.IsPrimary)
            {
                return m;
            }
        }

        if (monitors.Count > 0)
        {
            return monitors[0];
        }

        IntPtr primary = GetPrimaryMonitorHandle();
        return new MonitorInfoItem(primary, @"\\.\DISPLAY1", GetPrimaryMonitorBoundsPx(), true);
    }

    /// <summary>
    /// Returns the physical pixel bounds of the primary monitor.
    /// </summary>
    public static RECT GetPrimaryMonitorBoundsPx()
    {
        IntPtr hMonitor = GetPrimaryMonitorHandle();
        var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };

        if (GetMonitorInfo(hMonitor, ref info))
        {
            return info.rcMonitor;
        }

        return new RECT { Left = 0, Top = 0, Right = 1920, Bottom = 1080 };
    }

    public static double GetMonitorDpiScale(IntPtr hMonitor)
    {
        if (hMonitor != IntPtr.Zero)
        {
            try
            {
                if (GetDpiForMonitor(hMonitor, MDT_EFFECTIVE_DPI, out uint dpiX, out _) == 0 && dpiX > 0)
                {
                    return dpiX / 96.0;
                }
            }
            catch
            {
            }
        }

        return 1.0;
    }

    public static bool TryGetMonitorBoundsForWindow(IntPtr hwnd, out IntPtr hMonitor, out RECT monitorBounds)
    {
        hMonitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
        var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };

        if (hMonitor != IntPtr.Zero && GetMonitorInfo(hMonitor, ref info))
        {
            monitorBounds = info.rcMonitor;
            return true;
        }

        monitorBounds = default;
        return false;
    }

    public static string GetWindowClassName(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
        {
            return string.Empty;
        }

        var buffer = new StringBuilder(128);
        int length = GetClassName(hwnd, buffer, buffer.Capacity);
        return length > 0 ? buffer.ToString() : string.Empty;
    }

    public static double GetWindowDpiScale(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
        {
            return 1.0;
        }

        uint dpi = GetDpiForWindow(hwnd);
        return dpi > 0 ? dpi / 96.0 : 1.0;
    }

    private delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdcMonitor, ref RECT lprcMonitor, IntPtr dwData);

    private static IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex) =>
        IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, nIndex) : new IntPtr(GetWindowLong32(hWnd, nIndex));

    private static IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong) =>
        IntPtr.Size == 8
            ? SetWindowLongPtr64(hWnd, nIndex, dwNewLong)
            : new IntPtr(SetWindowLong32(hWnd, nIndex, dwNewLong.ToInt32()));

    [DllImport("user32.dll", EntryPoint = "GetWindowLong", SetLastError = true)]
    private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLong", SetLastError = true)]
    private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(
        IntPtr hWnd,
        IntPtr hWndInsertAfter,
        int X,
        int Y,
        int cx,
        int cy,
        uint uFlags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfo", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfoEx(IntPtr hMonitor, ref MONITORINFOEX lpmi);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, MonitorEnumProc lpfnEnum, IntPtr dwData);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(IntPtr hmonitor, int dpiType, out uint dpiX, out uint dpiY);

    [DllImport("shell32.dll")]
    public static extern int SHQueryUserNotificationState(out QUERY_USER_NOTIFICATION_STATE pquns);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

    /// <summary>
    /// Enables dark immersive Windows 10/11 title bar chrome when supported by the OS.
    /// </summary>
    public static void TryEnableDarkTitleBar(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        try
        {
            int enabled = 1;
            if (DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref enabled, Marshal.SizeOf<int>()) != 0)
            {
                _ = DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref enabled, Marshal.SizeOf<int>());
            }
        }
        catch
        {
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
}
