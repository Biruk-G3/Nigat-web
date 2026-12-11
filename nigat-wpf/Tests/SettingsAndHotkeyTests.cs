using System;
using System.IO;
using Nigat.Core;
using Nigat.Settings;
using Xunit;

namespace Nigat.Tests;

public sealed class SettingsAndHotkeyTests
{
    [Fact]
    public void SettingsService_SavesAtomicallyAndReloadsValues()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "nigat-test-" + Guid.NewGuid().ToString("N"));
        string settingsPath = Path.Combine(tempDir, "settings.json");

        try
        {
            var service = new SettingsService(settingsPath);
            service.Update(s =>
            {
                s.Language = "am";
                s.ShowEthiopianDatePrimary = false;
                s.TimeMode = EthiopianTimeMode.Standard24h;
                s.EnabledPanels = ["home", "music"];
                string[] customOrder = [.. NigatSettings.CanonicalPanelIds];
                Array.Reverse(customOrder);
                s.PanelOrder = [.. customOrder];
                s.HoverCollapseDelayMs = 450;
                s.MonitorDeviceName = @"\\.\DISPLAY2";
                s.PowerCutAlertEnabled = false;
                s.LowBatteryPercent = 25;
                s.CriticalBatteryPercent = 12;
                s.GlobalHotkey = "ctrl + shift + n";
                s.FirstLaunchCompleted = true;
                s.LicenseKeyStub = "NIGAT-TEST-0001";
            });

            Assert.True(File.Exists(settingsPath));
            Assert.False(File.Exists(settingsPath + ".tmp"));

            var reloaded = new SettingsService(settingsPath);
            Assert.Equal("am", reloaded.Current.Language);
            Assert.False(reloaded.Current.ShowEthiopianDatePrimary);
            Assert.Equal(EthiopianTimeMode.Standard24h, reloaded.Current.TimeMode);
            Assert.Equal(["home", "music"], reloaded.Current.EnabledPanels);
            string[] expectedOrder = [.. NigatSettings.CanonicalPanelIds];
            Array.Reverse(expectedOrder);
            Assert.Equal(expectedOrder, reloaded.Current.PanelOrder);
            Assert.Equal(450, reloaded.Current.HoverCollapseDelayMs);
            Assert.Equal(@"\\.\DISPLAY2", reloaded.Current.MonitorDeviceName);
            Assert.False(reloaded.Current.PowerCutAlertEnabled);
            Assert.Equal(25, reloaded.Current.LowBatteryPercent);
            Assert.Equal(12, reloaded.Current.CriticalBatteryPercent);
            Assert.Equal("Ctrl+Shift+N", reloaded.Current.GlobalHotkey);
            Assert.True(reloaded.Current.FirstLaunchCompleted);
            Assert.Equal("NIGAT-TEST-0001", reloaded.Current.LicenseKeyStub);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public void SettingsService_RecoversDefaultsWhenJsonCorrupt()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "nigat-test-" + Guid.NewGuid().ToString("N"));
        string settingsPath = Path.Combine(tempDir, "settings.json");

        try
        {
            Directory.CreateDirectory(tempDir);
            File.WriteAllText(settingsPath, "{corrupt json");

            var service = new SettingsService(settingsPath);
            Assert.Equal("en", service.Current.Language);
            Assert.Equal(250, service.Current.HoverCollapseDelayMs);
            Assert.Equal(NigatSettings.DefaultHotkey, service.Current.GlobalHotkey);
            Assert.Equal(NigatSettings.CanonicalPanelIds.Length, service.Current.EnabledPanels.Count);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public void NigatSettings_NormalizesInvalidBoundsAndEmptyPanels()
    {
        var settings = new NigatSettings
        {
            Language = "fr",
            HoverCollapseDelayMs = 20,
            LowBatteryPercent = 90,
            CriticalBatteryPercent = 80,
            EnabledPanels = [],
            PanelOrder = ["power"],
            GlobalHotkey = "InvalidKeyOnly"
        };

        settings.Normalize();

        Assert.Equal("en", settings.Language);
        Assert.Equal(100, settings.HoverCollapseDelayMs);
        Assert.Equal(50, settings.LowBatteryPercent);
        Assert.Equal(48, settings.CriticalBatteryPercent);
        Assert.Equal(["home"], settings.EnabledPanels);
        Assert.Equal(NigatSettings.CanonicalPanelIds.Length, settings.PanelOrder.Count);
        Assert.Equal("power", settings.PanelOrder[0]);
        Assert.Equal(NigatSettings.DefaultHotkey, settings.GlobalHotkey);
    }

    [Theory]
    [InlineData("ctrl+alt+n", true, "Ctrl+Alt+N", 0x4Eu)]
    [InlineData("Shift + Alt + F9", true, "Alt+Shift+F9", 0x78u)]
    [InlineData("win+ctrl+space", true, "Ctrl+Win+Space", 0x20u)]
    [InlineData("N", false, "", 0u)]
    [InlineData("Ctrl+Alt+A+B", false, "", 0u)]
    public void GlobalHotkeyParser_ParsesAndValidatesChords(
        string input,
        bool expectedValid,
        string expectedNormalized,
        uint expectedVk)
    {
        bool ok = GlobalHotkeyParser.TryParse(input, out uint mods, out uint vk, out string normalized);

        Assert.Equal(expectedValid, ok);
        Assert.Equal(expectedNormalized, normalized);
        Assert.Equal(expectedVk, vk);
        if (expectedValid)
        {
            Assert.NotEqual(0u, mods & GlobalHotkeyParser.ModNoRepeat);
        }
    }

    [Fact]
    public void HoverTracker_RespectsCustomDelayAndPinnedHotkeyToggle()
    {
        var tracker = new HoverTracker { CollapseDelayMs = 500 };
        var t0 = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        // Hotkey expands notch even with cursor far away.
        Assert.True(tracker.TogglePinnedOpen());
        Assert.True(tracker.IsExpanded);
        Assert.True(tracker.IsPinnedOpen);

        // Updating with cursor outside while pinned stays open.
        Assert.False(tracker.Update(100, 400, 900, 0, 1020, 28, 1.0, t0.AddMilliseconds(600)));
        Assert.True(tracker.IsExpanded);

        // Cursor enters then leaves -> waits full 500 ms before collapsing.
        Assert.False(tracker.Update(960, 10, 900, 0, 1020, 28, 1.0, t0.AddMilliseconds(700)));
        Assert.False(tracker.Update(100, 400, 900, 0, 1020, 28, 1.0, t0.AddMilliseconds(1050)));
        Assert.True(tracker.IsExpanded);

        Assert.True(tracker.Update(100, 400, 900, 0, 1020, 28, 1.0, t0.AddMilliseconds(1250)));
        Assert.False(tracker.IsExpanded);
        Assert.False(tracker.IsPinnedOpen);
    }
}
