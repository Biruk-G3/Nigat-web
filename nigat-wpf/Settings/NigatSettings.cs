using System;
using System.Collections.Generic;
using Nigat.Core;

namespace Nigat.Settings;

/// <summary>
/// Persisted user configuration for Nigat (ንጋት), stored in %APPDATA%\Nigat\settings.json.
/// Pure .NET 8 model with no WPF dependencies so it can be unit-tested directly.
/// </summary>
public sealed class NigatSettings
{
    public static readonly string[] CanonicalPanelIds =
    [
        "home",
        "music",
        "volume",
        "calendar",
        "clipboard",
        "downloads",
        "controls",
        "shelf",
        "converter",
        "timers",
        "stats",
        "screentime",
        "weather",
        "links",
        "emoji",
        "color",
        "message",
        "sounds",
        "snippets",
        "scratchpad",
        "notes",
        "power",
        "remote",
        "ports",
        "devtools",
        "macros",
        "license"
    ];

    public static readonly string[] CanonicalThemeIds =
    [
        "obsidian-gold",
        "emerald",
        "sapphire",
        "crimson",
        "mocha"
    ];

    public const string DefaultHotkey = "Ctrl+Alt+N";
    public const string DefaultThemeId = "obsidian-gold";

    public string Language { get; set; } = "en";

    public string ThemeId { get; set; } = DefaultThemeId;

    public bool ShowEthiopianDatePrimary { get; set; } = true;

    public EthiopianTimeMode TimeMode { get; set; } = EthiopianTimeMode.EthiopianTime;

    public List<string> EnabledPanels { get; set; } = [.. CanonicalPanelIds];

    public List<string> PanelOrder { get; set; } = [.. CanonicalPanelIds];

    public int HoverCollapseDelayMs { get; set; } = 250;

    /// <summary>
    /// Empty string targets the primary monitor automatically; otherwise matches MONITORINFOEX.szDevice (e.g. \\.\DISPLAY1).
    /// </summary>
    public string MonitorDeviceName { get; set; } = string.Empty;

    public bool PowerCutAlertEnabled { get; set; } = true;

    public int LowBatteryPercent { get; set; } = 20;

    public int CriticalBatteryPercent { get; set; } = 10;

    public string GlobalHotkey { get; set; } = DefaultHotkey;

    public bool FirstLaunchCompleted { get; set; }

    /// <summary>
    /// License key placeholder / entered key synced with LicenseService.
    /// </summary>
    public string LicenseKeyStub { get; set; } = string.Empty;

    /// <summary>
    /// UTC date (yyyy-MM-dd) when the last-2-days gentle trial reminder pill was shown.
    /// </summary>
    public string LastTrialReminderDate { get; set; } = string.Empty;

    /// <summary>
    /// Optional HTTPS URL pointing to a static revoked-license JSON list; failures are ignored offline.
    /// </summary>
    public string RevocationListUrl { get; set; } = string.Empty;

    public NigatSettings Clone() => new()
    {
        Language = Language,
        ThemeId = ThemeId,
        ShowEthiopianDatePrimary = ShowEthiopianDatePrimary,
        TimeMode = TimeMode,
        EnabledPanels = [.. EnabledPanels],
        PanelOrder = [.. PanelOrder],
        HoverCollapseDelayMs = HoverCollapseDelayMs,
        MonitorDeviceName = MonitorDeviceName,
        PowerCutAlertEnabled = PowerCutAlertEnabled,
        LowBatteryPercent = LowBatteryPercent,
        CriticalBatteryPercent = CriticalBatteryPercent,
        GlobalHotkey = GlobalHotkey,
        FirstLaunchCompleted = FirstLaunchCompleted,
        LicenseKeyStub = LicenseKeyStub,
        LastTrialReminderDate = LastTrialReminderDate,
        RevocationListUrl = RevocationListUrl
    };

    public void Normalize()
    {
        Language = string.Equals(Language, "am", StringComparison.OrdinalIgnoreCase) ? "am" : "en";

        string trimmedTheme = ThemeId?.Trim().ToLowerInvariant() ?? string.Empty;
        ThemeId = Array.Exists(CanonicalThemeIds, t => string.Equals(t, trimmedTheme, StringComparison.OrdinalIgnoreCase))
            ? trimmedTheme
            : DefaultThemeId;

        if (!Enum.IsDefined(typeof(EthiopianTimeMode), TimeMode))
        {
            TimeMode = EthiopianTimeMode.EthiopianTime;
        }

        HoverCollapseDelayMs = Math.Clamp(HoverCollapseDelayMs, 100, 1000);
        LowBatteryPercent = Math.Clamp(LowBatteryPercent, 10, 50);
        CriticalBatteryPercent = Math.Clamp(CriticalBatteryPercent, 3, Math.Max(3, LowBatteryPercent - 2));

        // Normalize PanelOrder to contain every canonical ID exactly once.
        var validSet = new HashSet<string>(CanonicalPanelIds, StringComparer.OrdinalIgnoreCase);
        var normalizedOrder = new List<string>(CanonicalPanelIds.Length);
        if (PanelOrder is not null)
        {
            foreach (string id in PanelOrder)
            {
                string trimmed = id?.Trim().ToLowerInvariant() ?? string.Empty;
                if (validSet.Contains(trimmed) && !normalizedOrder.Contains(trimmed, StringComparer.OrdinalIgnoreCase))
                {
                    normalizedOrder.Add(trimmed);
                }
            }
        }

        foreach (string canonical in CanonicalPanelIds)
        {
            if (!normalizedOrder.Contains(canonical, StringComparer.OrdinalIgnoreCase))
            {
                normalizedOrder.Add(canonical);
            }
        }
        PanelOrder = normalizedOrder;

        // Normalize EnabledPanels and ensure at least one panel remains enabled.
        var normalizedEnabled = new List<string>();
        if (EnabledPanels is not null)
        {
            foreach (string id in EnabledPanels)
            {
                string trimmed = id?.Trim().ToLowerInvariant() ?? string.Empty;
                if (validSet.Contains(trimmed) && !normalizedEnabled.Contains(trimmed, StringComparer.OrdinalIgnoreCase))
                {
                    normalizedEnabled.Add(trimmed);
                }
            }
        }

        if (normalizedEnabled.Count == 0)
        {
            normalizedEnabled.Add("home");
        }
        EnabledPanels = normalizedEnabled;

        MonitorDeviceName = (MonitorDeviceName ?? string.Empty).Trim();
        LicenseKeyStub = (LicenseKeyStub ?? string.Empty).Trim();

        if (GlobalHotkeyParser.TryParse(GlobalHotkey, out _, out _, out string normalizedHotkey))
        {
            GlobalHotkey = normalizedHotkey;
        }
        else
        {
            GlobalHotkey = DefaultHotkey;
        }
    }
}
