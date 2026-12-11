using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace Nigat.Core;

/// <summary>
/// Computes DPI-accurate top-center coordinates on the selected (or primary) monitor.
/// </summary>
internal static class DisplayPositioner
{
    /// <summary>
    /// Positions the target WPF window flush against the top edge and centered horizontally
    /// on the selected monitor (or primary monitor if empty/disconnected), accounting for PerMonitorV2 DPI scaling.
    /// </summary>
    public static void PositionAtTopCenter(Window window, string? targetMonitorDeviceName = null)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        Win32Interop.MonitorInfoItem monitor = Win32Interop.ResolveTargetMonitor(targetMonitorDeviceName);
        Win32Interop.RECT monitorPx = monitor.BoundsPx;

        double targetWidthDip = window.Width > 0 ? window.Width : window.ActualWidth;
        double targetDpiScale = Win32Interop.GetMonitorDpiScale(monitor.Handle);
        if (targetDpiScale <= 0)
        {
            targetDpiScale = hwnd != IntPtr.Zero ? Win32Interop.GetWindowDpiScale(hwnd) : 1.0;
        }

        if (hwnd != IntPtr.Zero &&
            PresentationSource.FromVisual(window) is HwndSource source &&
            source.CompositionTarget is not null &&
            Win32Interop.TryGetMonitorBoundsForWindow(hwnd, out IntPtr currentMonitor, out _) &&
            currentMonitor == monitor.Handle)
        {
            DpiScale dpi = VisualTreeHelper.GetDpi(window);
            targetDpiScale = dpi.DpiScaleX;
        }

        // Compute top-center in physical pixels first, then convert to DIPs/SetWindowPos-friendly coordinates.
        double widthPx = targetWidthDip * targetDpiScale;
        double leftPx = monitorPx.Left + ((monitorPx.Width - widthPx) / 2.0);

        window.Left = Math.Round(leftPx / targetDpiScale);
        window.Top = Math.Round(monitorPx.Top / targetDpiScale);
    }
}
