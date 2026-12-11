using System;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Nigat.Services;

public enum KeepAwakeDuration
{
    Off,
    Minutes15,
    Hours1,
    Indefinite
}

/// <summary>
/// Real Windows quick utilities:
/// - Keep Awake (SetThreadExecutionState)
/// - Dark/Light Windows Theme toggle (HKCU Personalize + WM_SETTINGCHANGE)
/// - Lock PC (LockWorkStation)
/// - Show/Hide Explorer Hidden Files
/// </summary>
public sealed class QuickControlsService : IDisposable
{
    private const uint ES_CONTINUOUS = 0x80000000;
    private const uint ES_SYSTEM_REQUIRED = 0x00000001;
    private const uint ES_DISPLAY_REQUIRED = 0x00000002;

    private const int HWND_BROADCAST = 0xffff;
    private const uint WM_SETTINGCHANGE = 0x001A;
    private const uint SMTO_ABORTIFHUNG = 0x0002;

    private DateTime? _keepAwakeUntilUtc;

    public KeepAwakeDuration AwakeMode { get; private set; } = KeepAwakeDuration.Off;

    public void SetKeepAwake(KeepAwakeDuration duration)
    {
        AwakeMode = duration;
        _keepAwakeUntilUtc = duration switch
        {
            KeepAwakeDuration.Minutes15 => DateTime.UtcNow.AddMinutes(15),
            KeepAwakeDuration.Hours1 => DateTime.UtcNow.AddHours(1),
            _ => null
        };

        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        if (duration == KeepAwakeDuration.Off)
        {
            _ = SetThreadExecutionState(ES_CONTINUOUS);
        }
        else
        {
            _ = SetThreadExecutionState(ES_CONTINUOUS | ES_DISPLAY_REQUIRED | ES_SYSTEM_REQUIRED);
        }
    }

    public bool Tick(DateTime utcNow)
    {
        if (AwakeMode != KeepAwakeDuration.Off &&
            _keepAwakeUntilUtc.HasValue &&
            utcNow >= _keepAwakeUntilUtc.Value)
        {
            SetKeepAwake(KeepAwakeDuration.Off);
            return true;
        }
        return false;
    }

    public bool IsDarkModeEnabled()
    {
        if (!OperatingSystem.IsWindows())
        {
            return true;
        }

        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize", writable: false);
            object? val = key?.GetValue("AppsUseLightTheme");
            return val is int i && i == 0;
        }
        catch
        {
            return true;
        }
    }

    public bool ToggleDarkMode()
    {
        if (!OperatingSystem.IsWindows())
        {
            return true;
        }

        bool currentlyDark = IsDarkModeEnabled();
        int nextLightValue = currentlyDark ? 1 : 0;

        try
        {
            using RegistryKey? key = Registry.CurrentUser.CreateSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize", writable: true);
            key?.SetValue("AppsUseLightTheme", nextLightValue, RegistryValueKind.DWord);
            key?.SetValue("SystemUsesLightTheme", nextLightValue, RegistryValueKind.DWord);
            BroadcastSettingChange("ImmersiveColorSet");
            return !currentlyDark;
        }
        catch
        {
            return currentlyDark;
        }
    }

    public bool AreHiddenFilesVisible()
    {
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", writable: false);
            object? val = key?.GetValue("Hidden");
            return val is int i && i == 1;
        }
        catch
        {
            return false;
        }
    }

    public bool ToggleHiddenFiles()
    {
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        bool visible = AreHiddenFilesVisible();
        int next = visible ? 2 : 1;

        try
        {
            using RegistryKey? key = Registry.CurrentUser.CreateSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", writable: true);
            key?.SetValue("Hidden", next, RegistryValueKind.DWord);
            BroadcastSettingChange("ShellState");
            return !visible;
        }
        catch
        {
            return visible;
        }
    }

    public void LockPc()
    {
        if (OperatingSystem.IsWindows())
        {
            _ = LockWorkStation();
        }
    }

    private static void BroadcastSettingChange(string lParam)
    {
        IntPtr strPtr = IntPtr.Zero;
        try
        {
            strPtr = Marshal.StringToHGlobalUni(lParam);
            _ = SendMessageTimeout(
                new IntPtr(HWND_BROADCAST),
                WM_SETTINGCHANGE,
                IntPtr.Zero,
                strPtr,
                SMTO_ABORTIFHUNG,
                250,
                out _);
        }
        catch
        {
        }
        finally
        {
            if (strPtr != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(strPtr);
            }
        }
    }

    public void Dispose()
    {
        if (AwakeMode != KeepAwakeDuration.Off)
        {
            SetKeepAwake(KeepAwakeDuration.Off);
        }
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint SetThreadExecutionState(uint esFlags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool LockWorkStation();

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessageTimeout(
        IntPtr hWnd,
        uint Msg,
        IntPtr wParam,
        IntPtr lParam,
        uint fuFlags,
        uint uTimeout,
        out IntPtr lpdwResult);
}
