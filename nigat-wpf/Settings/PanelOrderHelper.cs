using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Nigat.Core;
using Nigat.Localization;

namespace Nigat.Settings;

public sealed class PanelItemState
{
    public required string Id { get; init; }
    public required bool Enabled { get; set; }
}

/// <summary>
/// Shared UI builders and drag-and-drop panel reordering logic used by both
/// SettingsWindow and FirstLaunchWindow so Setup and Settings stay 1:1 identical.
/// </summary>
internal static class PanelOrderHelper
{
    private const string DragDataFormat = "NigatPanelReorderId";

    private static readonly HashSet<string> CorePanelIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "home", "calendar", "timers", "music", "notes", "power", "remote", "ports", "devtools", "macros", "license"
    };

    public static void LoadStatesFromSettings(NigatSettings settings, List<PanelItemState> target)
    {
        target.Clear();
        foreach (string id in settings.PanelOrder)
        {
            bool enabled = settings.EnabledPanels.Contains(id, StringComparer.OrdinalIgnoreCase);
            target.Add(new PanelItemState { Id = id, Enabled = enabled });
        }
    }

    public static void SetAllEnabled(List<PanelItemState> states, bool coreOnly)
    {
        foreach (PanelItemState item in states)
        {
            item.Enabled = !coreOnly || CorePanelIds.Contains(item.Id);
        }

        if (!states.Any(p => p.Enabled) && states.Count > 0)
        {
            states[0].Enabled = true;
        }
    }

    public static void BuildDraggablePanelRows(
        StackPanel host,
        List<PanelItemState> states,
        Action onStateChanged)
    {
        host.Children.Clear();

        var loc = LocalizationService.Instance;
        Style checkStyle = (Style)Application.Current.FindResource("NigatDarkCheckBoxStyle");
        Style secondaryBtn = (Style)Application.Current.FindResource("NigatSecondaryButtonStyle");
        Brush rowBg = (Brush)Application.Current.FindResource("NigatHeaderPillBrush");
        Brush rowBorder = (Brush)Application.Current.FindResource("NigatCardBorderBrush");
        Brush goldBrush = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        Brush mutedBrush = (Brush)Application.Current.FindResource("NigatTextMutedBrush");

        Point dragStartPoint = default;
        bool dragTracking = false;

        for (int i = 0; i < states.Count; i++)
        {
            int index = i;
            PanelItemState state = states[i];

            var row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var grip = new TextBlock
            {
                Text = "⋮⋮",
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = mutedBrush,
                Cursor = Cursors.SizeNS,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(2, 0, 10, 0),
                ToolTip = "Drag up or down to reorder Home launcher & bottom dock"
            };

            var checkbox = new CheckBox
            {
                Style = checkStyle,
                Content = GetPanelDisplayName(state.Id),
                IsChecked = state.Enabled,
                VerticalAlignment = VerticalAlignment.Center
            };
            checkbox.Checked += (_, _) =>
            {
                state.Enabled = true;
                onStateChanged();
            };
            checkbox.Unchecked += (_, _) =>
            {
                if (states.Count(p => p.Enabled) <= 1)
                {
                    checkbox.IsChecked = true;
                    return;
                }
                state.Enabled = false;
                onStateChanged();
            };

            var orderTag = new TextBlock
            {
                Text = $"#{index + 1}",
                FontSize = 10.5,
                FontFamily = new FontFamily("Consolas"),
                Foreground = mutedBrush,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 8, 0)
            };

            var upButton = new Button
            {
                Style = secondaryBtn,
                Content = loc.GetString("MoveUpLabel"),
                FontSize = 11,
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(0, 0, 5, 0),
                IsEnabled = index > 0
            };
            upButton.Click += (_, _) =>
            {
                if (index <= 0) return;
                (states[index - 1], states[index]) = (states[index], states[index - 1]);
                BuildDraggablePanelRows(host, states, onStateChanged);
                onStateChanged();
            };

            var downButton = new Button
            {
                Style = secondaryBtn,
                Content = loc.GetString("MoveDownLabel"),
                FontSize = 11,
                Padding = new Thickness(8, 3, 8, 3),
                IsEnabled = index < states.Count - 1
            };
            downButton.Click += (_, _) =>
            {
                if (index >= states.Count - 1) return;
                (states[index + 1], states[index]) = (states[index], states[index + 1]);
                BuildDraggablePanelRows(host, states, onStateChanged);
                onStateChanged();
            };

            Grid.SetColumn(grip, 0);
            Grid.SetColumn(checkbox, 1);
            Grid.SetColumn(orderTag, 2);
            Grid.SetColumn(upButton, 3);
            Grid.SetColumn(downButton, 4);

            row.Children.Add(grip);
            row.Children.Add(checkbox);
            row.Children.Add(orderTag);
            row.Children.Add(upButton);
            row.Children.Add(downButton);

            var rowCard = new Border
            {
                Background = rowBg,
                BorderBrush = rowBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(0, 0, 0, 5),
                AllowDrop = true,
                Tag = state.Id,
                Child = row
            };

            rowCard.PreviewMouseLeftButtonDown += (_, e) =>
            {
                if (IsInsideInteractiveButton(e.OriginalSource as DependencyObject))
                {
                    dragTracking = false;
                    return;
                }

                dragStartPoint = e.GetPosition(null);
                dragTracking = true;
            };

            rowCard.PreviewMouseLeftButtonUp += (_, _) => dragTracking = false;

            rowCard.PreviewMouseMove += (_, e) =>
            {
                if (!dragTracking || e.LeftButton != MouseButtonState.Pressed)
                {
                    return;
                }

                Point current = e.GetPosition(null);
                if (Math.Abs(current.X - dragStartPoint.X) < SystemParameters.MinimumHorizontalDragDistance &&
                    Math.Abs(current.Y - dragStartPoint.Y) < SystemParameters.MinimumVerticalDragDistance)
                {
                    return;
                }

                dragTracking = false;
                var data = new DataObject(DragDataFormat, state.Id);
                DragDrop.DoDragDrop(rowCard, data, DragDropEffects.Move);
            };

            rowCard.DragOver += (_, e) =>
            {
                if (!e.Data.GetDataPresent(DragDataFormat))
                {
                    e.Effects = DragDropEffects.None;
                    return;
                }

                e.Effects = DragDropEffects.Move;
                e.Handled = true;

                Point pos = e.GetPosition(rowCard);
                bool insertBefore = pos.Y < rowCard.ActualHeight * 0.5;
                rowCard.BorderBrush = goldBrush;
                rowCard.BorderThickness = insertBefore
                    ? new Thickness(1, 2.5, 1, 1)
                    : new Thickness(1, 1, 1, 2.5);

                AutoScrollAncestorIfNeeded(host, e);
            };

            rowCard.DragLeave += (_, _) =>
            {
                rowCard.BorderBrush = rowBorder;
                rowCard.BorderThickness = new Thickness(1);
            };

            rowCard.Drop += (_, e) =>
            {
                rowCard.BorderBrush = rowBorder;
                rowCard.BorderThickness = new Thickness(1);

                if (e.Data.GetData(DragDataFormat) is not string draggedId ||
                    string.Equals(draggedId, state.Id, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                e.Handled = true;

                int fromIndex = states.FindIndex(p => string.Equals(p.Id, draggedId, StringComparison.OrdinalIgnoreCase));
                int toIndex = states.FindIndex(p => string.Equals(p.Id, state.Id, StringComparison.OrdinalIgnoreCase));
                if (fromIndex < 0 || toIndex < 0 || fromIndex == toIndex)
                {
                    return;
                }

                bool insertBefore = e.GetPosition(rowCard).Y < rowCard.ActualHeight * 0.5;
                int insertAt = insertBefore ? toIndex : toIndex + 1;
                if (fromIndex < insertAt)
                {
                    insertAt--;
                }

                PanelItemState moved = states[fromIndex];
                states.RemoveAt(fromIndex);
                insertAt = Math.Clamp(insertAt, 0, states.Count);
                states.Insert(insertAt, moved);

                BuildDraggablePanelRows(host, states, onStateChanged);
                onStateChanged();
            };

            host.Children.Add(rowCard);
        }

        onStateChanged();
    }

    public static string GetPanelDisplayName(string id)
    {
        var loc = LocalizationService.Instance;
        return id switch
        {
            "home" => loc.GetString("NavHome"),
            "music" => loc.GetString("NavMusic"),
            "volume" => loc.GetString("NavVolume"),
            "calendar" => loc.GetString("NavCalendar"),
            "clipboard" => loc.GetString("NavClipboard"),
            "downloads" => loc.GetString("NavDownloads"),
            "controls" => loc.GetString("NavControls"),
            "shelf" => loc.GetString("NavShelf"),
            "converter" => loc.GetString("NavConverter"),
            "timers" => loc.GetString("NavTimers"),
            "stats" => loc.GetString("NavStats"),
            "screentime" => loc.GetString("NavScreenTime"),
            "weather" => loc.GetString("NavWeather"),
            "links" => loc.GetString("NavLinks"),
            "emoji" => loc.GetString("NavEmoji"),
            "color" => loc.GetString("NavColor"),
            "message" => loc.GetString("NavMessage"),
            "sounds" => loc.GetString("NavSounds"),
            "snippets" => loc.GetString("NavSnippets"),
            "scratchpad" => loc.GetString("NavScratchpad"),
            "notes" => loc.GetString("NavNotes"),
            "power" => loc.GetString("NavPower"),
            "remote" => loc.GetString("PanelRemoteTitle"),
            "ports" => loc.GetString("PanelPortsTitle"),
            "devtools" => loc.GetString("PanelDevToolsTitle"),
            "macros" => loc.GetString("PanelMacrosTitle"),
            "license" => loc.GetString("PanelLicenseTitle"),
            _ => id
        };
    }

    public static void PopulateMonitorCombo(ComboBox combo, string currentDeviceName)
    {
        combo.Items.Clear();
        combo.Items.Add(new ComboBoxItem
        {
            Tag = string.Empty,
            Content = LocalizationService.Instance.GetString("MonitorPrimaryAuto")
        });

        foreach (Win32Interop.MonitorInfoItem monitor in Win32Interop.GetMonitors())
        {
            combo.Items.Add(new ComboBoxItem
            {
                Tag = monitor.DeviceName,
                Content = monitor.DisplayLabel
            });
        }

        SelectComboByTag(combo, currentDeviceName);
        if (combo.SelectedIndex < 0)
        {
            combo.SelectedIndex = 0;
        }
    }

    public static void PopulatePercentCombo(ComboBox combo, int[] presets, int currentValue)
    {
        combo.Items.Clear();
        var values = new SortedSet<int>(presets) { currentValue };
        foreach (int v in values)
        {
            combo.Items.Add(new ComboBoxItem
            {
                Tag = v,
                Content = $"{v}%"
            });
        }

        foreach (object item in combo.Items)
        {
            if (item is ComboBoxItem cbi && cbi.Tag is int val && val == currentValue)
            {
                combo.SelectedItem = cbi;
                break;
            }
        }
    }

    public static void SelectComboByTag(ComboBox combo, string tagValue)
    {
        foreach (object item in combo.Items)
        {
            if (item is ComboBoxItem cbi &&
                cbi.Tag is string tag &&
                string.Equals(tag, tagValue, StringComparison.OrdinalIgnoreCase))
            {
                combo.SelectedItem = cbi;
                return;
            }
        }
    }

    private static bool IsInsideInteractiveButton(DependencyObject? element)
    {
        while (element is not null)
        {
            if (element is ButtonBase)
            {
                return true;
            }
            element = VisualTreeHelper.GetParent(element);
        }
        return false;
    }

    private static void AutoScrollAncestorIfNeeded(DependencyObject child, DragEventArgs e)
    {
        DependencyObject? current = VisualTreeHelper.GetParent(child);
        while (current is not null)
        {
            if (current is ScrollViewer sv)
            {
                Point p = e.GetPosition(sv);
                if (p.Y < 28)
                {
                    sv.ScrollToVerticalOffset(Math.Max(0, sv.VerticalOffset - 14));
                }
                else if (p.Y > sv.ViewportHeight - 28)
                {
                    sv.ScrollToVerticalOffset(sv.VerticalOffset + 14);
                }
                return;
            }
            current = VisualTreeHelper.GetParent(current);
        }
    }
}
