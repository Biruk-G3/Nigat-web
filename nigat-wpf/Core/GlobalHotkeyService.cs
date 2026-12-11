using System;

namespace Nigat.Core;

/// <summary>
/// Registers and unregisters Nigat's global Windows hotkey (default Ctrl+Alt+N)
/// against the NotchWindow HWND via RegisterHotKey / WM_HOTKEY.
/// </summary>
public sealed class GlobalHotkeyService : IDisposable
{
    public const int HotkeyId = 0x4E47; // "NG"

    private IntPtr _hwnd;
    private bool _isRegistered;

    public string ActiveHotkey { get; private set; } = string.Empty;

    public bool IsRegistered => _isRegistered;

    public bool Register(IntPtr hwnd, string hotkeyText, out string normalizedHotkey)
    {
        Unregister();
        normalizedHotkey = string.Empty;

        if (hwnd == IntPtr.Zero)
        {
            return false;
        }

        if (!GlobalHotkeyParser.TryParse(hotkeyText, out uint modifiers, out uint vk, out normalizedHotkey))
        {
            return false;
        }

        _hwnd = hwnd;
        _isRegistered = Win32Interop.RegisterHotKey(hwnd, HotkeyId, modifiers, vk);
        if (_isRegistered)
        {
            ActiveHotkey = normalizedHotkey;
        }
        else
        {
            ActiveHotkey = string.Empty;
        }

        return _isRegistered;
    }

    public void Unregister()
    {
        if (_isRegistered && _hwnd != IntPtr.Zero)
        {
            Win32Interop.UnregisterHotKey(_hwnd, HotkeyId);
        }

        _isRegistered = false;
        ActiveHotkey = string.Empty;
    }

    public void Dispose() => Unregister();
}
