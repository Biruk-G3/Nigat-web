using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace Nigat.Services;

public sealed record NigatThemeDefinition(
    string Id,
    string Name,
    string PillHex,
    string PanelHex,
    string CardHex,
    string DockHex,
    string DockHoverHex,
    string HeaderPillHex,
    string TextPrimaryHex,
    string TextMutedHex,
    string AccentHex,
    string SuccessHex,
    string AlertHex,
    string CardBorderHex,
    string PillHighlightHex);

/// <summary>
/// Manages Nigat's built-in obsidian & Ethiopian heritage themes and applies live
/// brush mutations across all open WPF windows without requiring an app restart.
/// </summary>
public static class ThemeService
{
    public const string DefaultThemeId = "obsidian-gold";

    public static readonly IReadOnlyList<NigatThemeDefinition> Themes =
    [
        new(
            Id: "obsidian-gold",
            Name: "Obsidian Gold",
            PillHex: "#0A0B0E",
            PanelHex: "#1C1C1E",
            CardHex: "#14161B",
            DockHex: "#121418",
            DockHoverHex: "#1E2026",
            HeaderPillHex: "#16181D",
            TextPrimaryHex: "#F5F5F7",
            TextMutedHex: "#8E8E93",
            AccentHex: "#FFB020",
            SuccessHex: "#1FA45B",
            AlertHex: "#E5484D",
            CardBorderHex: "#1CFFFFFF",
            PillHighlightHex: "#1FFFFFFF"),

        new(
            Id: "emerald",
            Name: "Abyssinian Emerald",
            PillHex: "#060D0A",
            PanelHex: "#13211B",
            CardHex: "#0D1914",
            DockHex: "#0A1410",
            DockHoverHex: "#182C23",
            HeaderPillHex: "#101F18",
            TextPrimaryHex: "#ECFDF5",
            TextMutedHex: "#7DA694",
            AccentHex: "#22C55E",
            SuccessHex: "#34D399",
            AlertHex: "#F87171",
            CardBorderHex: "#2634D399",
            PillHighlightHex: "#2234D399"),

        new(
            Id: "sapphire",
            Name: "Midnight Sapphire",
            PillHex: "#070A12",
            PanelHex: "#161E2E",
            CardHex: "#0F1522",
            DockHex: "#0C111C",
            DockHoverHex: "#1B263B",
            HeaderPillHex: "#141C2B",
            TextPrimaryHex: "#F0F9FF",
            TextMutedHex: "#8496B0",
            AccentHex: "#38BDF8",
            SuccessHex: "#2DD4BF",
            AlertHex: "#FB7185",
            CardBorderHex: "#2638BDF8",
            PillHighlightHex: "#2238BDF8"),

        new(
            Id: "crimson",
            Name: "Axum Crimson",
            PillHex: "#0E0709",
            PanelHex: "#231519",
            CardHex: "#180F12",
            DockHex: "#140B0E",
            DockHoverHex: "#2B191F",
            HeaderPillHex: "#1F1216",
            TextPrimaryHex: "#FFF1F2",
            TextMutedHex: "#A68890",
            AccentHex: "#FB7185",
            SuccessHex: "#4ADE80",
            AlertHex: "#F43F5E",
            CardBorderHex: "#26FB7185",
            PillHighlightHex: "#22FB7185"),

        new(
            Id: "mocha",
            Name: "Teff Mocha",
            PillHex: "#0E0A08",
            PanelHex: "#241C17",
            CardHex: "#19130F",
            DockHex: "#140F0C",
            DockHoverHex: "#2D221C",
            HeaderPillHex: "#201813",
            TextPrimaryHex: "#FEF3C7",
            TextMutedHex: "#A89588",
            AccentHex: "#F59E0B",
            SuccessHex: "#34D399",
            AlertHex: "#EF4444",
            CardBorderHex: "#24F59E0B",
            PillHighlightHex: "#22F59E0B")
    ];

    public static NigatThemeDefinition Current { get; private set; } = Themes[0];

    public static NigatThemeDefinition Resolve(string? themeId)
    {
        foreach (NigatThemeDefinition theme in Themes)
        {
            if (string.Equals(theme.Id, themeId, StringComparison.OrdinalIgnoreCase))
            {
                return theme;
            }
        }
        return Themes[0];
    }

    public static void ApplyTheme(string? themeId)
    {
        NigatThemeDefinition theme = Resolve(themeId);
        Current = theme;

        ResourceDictionary? resources = Application.Current?.Resources;
        if (resources is null)
        {
            return;
        }

        UpdateBrush(resources, "NigatPillBackgroundBrush", theme.PillHex);
        UpdateBrush(resources, "NigatPanelBackgroundBrush", theme.PanelHex);
        UpdateBrush(resources, "NigatCardBackgroundBrush", theme.CardHex);
        UpdateBrush(resources, "NigatDockBackgroundBrush", theme.DockHex);
        UpdateBrush(resources, "NigatDockHoverBrush", theme.DockHoverHex);
        UpdateBrush(resources, "NigatHeaderPillBrush", theme.HeaderPillHex);
        UpdateBrush(resources, "NigatTextPrimaryBrush", theme.TextPrimaryHex);
        UpdateBrush(resources, "NigatTextMutedBrush", theme.TextMutedHex);
        UpdateBrush(resources, "NigatAccentGoldBrush", theme.AccentHex);
        UpdateBrush(resources, "NigatStatusSuccessBrush", theme.SuccessHex);
        UpdateBrush(resources, "NigatStatusAlertBrush", theme.AlertHex);
        UpdateBrush(resources, "NigatCardBorderBrush", theme.CardBorderHex);
        UpdateBrush(resources, "NigatPillInnerHighlightBrush", theme.PillHighlightHex);
    }

    private static void UpdateBrush(ResourceDictionary resources, string key, string hex)
    {
        Color color = (Color)ColorConverter.ConvertFromString(hex);
        if (resources[key] is SolidColorBrush brush && !brush.IsFrozen)
        {
            brush.Color = color;
        }
        else
        {
            resources[key] = new SolidColorBrush(color);
        }
    }
}
