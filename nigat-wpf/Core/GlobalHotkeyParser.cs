using System;
using System.Collections.Generic;

namespace Nigat.Core;

/// <summary>
/// Pure .NET parser and formatter for Win32 global hotkey strings (e.g. "Ctrl+Alt+N").
/// Kept independent of HWND/WPF so it can be unit-tested on plain net8.0.
/// </summary>
public static class GlobalHotkeyParser
{
    public const uint ModAlt = 0x0001;
    public const uint ModControl = 0x0002;
    public const uint ModShift = 0x0004;
    public const uint ModWin = 0x0008;
    public const uint ModNoRepeat = 0x4000;

    public static bool TryParse(
        string? hotkeyText,
        out uint modifiers,
        out uint virtualKey,
        out string normalized)
    {
        modifiers = 0;
        virtualKey = 0;
        normalized = string.Empty;

        if (string.IsNullOrWhiteSpace(hotkeyText))
        {
            return false;
        }

        string[] parts = hotkeyText.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length < 2)
        {
            // Require at least one modifier key so single keys are never hijacked globally.
            return false;
        }

        uint parsedMods = 0;
        uint parsedVk = 0;
        string? keyDisplay = null;

        for (int i = 0; i < parts.Length; i++)
        {
            string token = parts[i];
            if (TryParseModifier(token, out uint modFlag))
            {
                parsedMods |= modFlag;
                continue;
            }

            if (keyDisplay is not null)
            {
                // More than one non-modifier key is invalid.
                return false;
            }

            if (!TryParseKey(token, out parsedVk, out keyDisplay))
            {
                return false;
            }
        }

        if (parsedMods == 0 || parsedVk == 0 || string.IsNullOrEmpty(keyDisplay))
        {
            return false;
        }

        var orderedTokens = new List<string>(5);
        if ((parsedMods & ModControl) != 0) orderedTokens.Add("Ctrl");
        if ((parsedMods & ModAlt) != 0) orderedTokens.Add("Alt");
        if ((parsedMods & ModShift) != 0) orderedTokens.Add("Shift");
        if ((parsedMods & ModWin) != 0) orderedTokens.Add("Win");
        orderedTokens.Add(keyDisplay);

        modifiers = parsedMods | ModNoRepeat;
        virtualKey = parsedVk;
        normalized = string.Join('+', orderedTokens);
        return true;
    }

    private static bool TryParseModifier(string token, out uint modFlag)
    {
        switch (token.ToUpperInvariant())
        {
            case "CTRL":
            case "CONTROL":
                modFlag = ModControl;
                return true;
            case "ALT":
            case "MENU":
                modFlag = ModAlt;
                return true;
            case "SHIFT":
                modFlag = ModShift;
                return true;
            case "WIN":
            case "WINDOWS":
                modFlag = ModWin;
                return true;
            default:
                modFlag = 0;
                return false;
        }
    }

    private static bool TryParseKey(string token, out uint vk, out string display)
    {
        string upper = token.Trim().ToUpperInvariant();

        // A - Z
        if (upper.Length == 1 && upper[0] >= 'A' && upper[0] <= 'Z')
        {
            vk = upper[0];
            display = upper;
            return true;
        }

        // 0 - 9
        if (upper.Length == 1 && upper[0] >= '0' && upper[0] <= '9')
        {
            vk = upper[0];
            display = upper;
            return true;
        }

        // F1 - F12
        if (upper.Length >= 2 && upper[0] == 'F' && int.TryParse(upper[1..], out int fn) && fn is >= 1 and <= 12)
        {
            vk = (uint)(0x70 + (fn - 1));
            display = $"F{fn}";
            return true;
        }

        switch (upper)
        {
            case "SPACE":
                vk = 0x20;
                display = "Space";
                return true;
            case "TAB":
                vk = 0x09;
                display = "Tab";
                return true;
            case "INSERT":
            case "INS":
                vk = 0x2D;
                display = "Insert";
                return true;
            case "DELETE":
            case "DEL":
                vk = 0x2E;
                display = "Delete";
                return true;
            case "HOME":
                vk = 0x24;
                display = "Home";
                return true;
            case "END":
                vk = 0x23;
                display = "End";
                return true;
            default:
                vk = 0;
                display = string.Empty;
                return false;
        }
    }
}
