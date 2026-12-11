using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Nigat.Services;

namespace Nigat.Panels;

public partial class PortsPanel : UserControl, IPanel
{
    private readonly PortWatcherService _service;
    private IReadOnlyList<ListeningPortEntry> _entries = [];
    private bool _devOnly = true;
    private int? _armedKillPid;

    public string Id => "ports";
    public string TitleKey => "PanelPortsTitle";
    public Geometry IconGeometry { get; } = Geometry.Parse("M4 7h16v3H4V7zm0 7h16v3H4v-3zm3-5v1m0 7v1");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 360.0;
    public UIElement View => this;

    public PortsPanel(PortWatcherService service)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        InitializeComponent();
        RefreshPorts();
    }

    public void OnActivated() => RefreshPorts();

    public void OnDeactivated() => _armedKillPid = null;

    public void RefreshLocalization() => RenderList();

    private void RefreshPorts()
    {
        _entries = _service.GetListeningPorts();
        _armedKillPid = null;
        RenderList();
    }

    private void RenderList()
    {
        PortsHost.Children.Clear();
        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        Brush primary = (Brush)Application.Current.FindResource("NigatTextPrimaryBrush");
        Brush muted = (Brush)Application.Current.FindResource("NigatTextMutedBrush");
        Brush alert = (Brush)Application.Current.FindResource("NigatStatusAlertBrush");
        Brush cardBg = (Brush)Application.Current.FindResource("NigatCardBackgroundBrush");
        Brush cardBorder = (Brush)Application.Current.FindResource("NigatCardBorderBrush");

        string query = FilterBox.Text.Trim();
        int shown = 0;

        foreach (ListeningPortEntry e in _entries)
        {
            if (_devOnly && !e.IsCommonDevPort && string.IsNullOrEmpty(query))
            {
                continue;
            }

            if (!string.IsNullOrEmpty(query))
            {
                bool matches = e.Port.ToString().Contains(query, StringComparison.OrdinalIgnoreCase) ||
                               e.ProcessName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                               e.ProcessId.ToString().Contains(query, StringComparison.OrdinalIgnoreCase);
                if (!matches) continue;
            }

            shown++;
            bool isArmed = _armedKillPid == e.ProcessId;

            var row = new Border
            {
                Background = cardBg,
                BorderBrush = isArmed ? alert : cardBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 0, 0, 5)
            };

            var dock = new DockPanel { LastChildFill = false };

            var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            left.Children.Add(new TextBlock
            {
                Text = $":{e.Port}",
                FontFamily = new FontFamily("Consolas"),
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = e.IsCommonDevPort ? gold : primary,
                Width = 62,
                VerticalAlignment = VerticalAlignment.Center
            });
            left.Children.Add(new TextBlock
            {
                Text = $"{e.ProcessName} (PID {e.ProcessId})",
                FontSize = 11.5,
                Foreground = primary,
                VerticalAlignment = VerticalAlignment.Center
            });
            left.Children.Add(new TextBlock
            {
                Text = $" · {e.LocalAddress}",
                FontSize = 10.5,
                Foreground = muted,
                VerticalAlignment = VerticalAlignment.Center
            });
            DockPanel.SetDock(left, Dock.Left);
            dock.Children.Add(left);

            var killBtn = new Button
            {
                Content = isArmed ? "Confirm Kill" : "Kill",
                Style = (Style)Application.Current.FindResource("NigatNotchButtonStyle"),
                Foreground = alert,
                BorderBrush = isArmed ? alert : cardBorder,
                Padding = new Thickness(9, 2.5, 9, 2.5)
            };
            int targetPid = e.ProcessId;
            killBtn.Click += (_, _) => HandleKillClick(targetPid);
            DockPanel.SetDock(killBtn, Dock.Right);
            dock.Children.Add(killBtn);

            row.Child = dock;
            PortsHost.Children.Add(row);
        }

        CountBadgeText.Text = $"{shown} shown ({_entries.Count} total)";
        DevOnlyButton.BorderBrush = _devOnly ? gold : cardBorder;
        DevOnlyButton.Foreground = _devOnly ? gold : muted;

        if (shown == 0)
        {
            PortsHost.Children.Add(new TextBlock
            {
                Text = _devOnly
                    ? "No common dev ports (:3000, :5173, :5000, :5432...) listening. Click 'Dev Ports' to view all."
                    : "No listening ports match filter.",
                FontSize = 11,
                Foreground = muted,
                Margin = new Thickness(4, 12, 4, 0)
            });
        }
    }

    private void HandleKillClick(int pid)
    {
        if (_armedKillPid != pid)
        {
            _armedKillPid = pid;
            StatusText.Text = $"Click 'Confirm Kill' again to terminate PID {pid}.";
            RenderList();
            return;
        }

        bool ok = _service.TryKillProcess(pid, out string message);
        StatusText.Foreground = (Brush)Application.Current.FindResource(
            ok ? "NigatStatusSuccessBrush" : "NigatStatusAlertBrush");
        StatusText.Text = message;
        RefreshPorts();
    }

    private void OnRefreshClick(object sender, RoutedEventArgs e) => RefreshPorts();

    private void OnToggleDevOnlyClick(object sender, RoutedEventArgs e)
    {
        _devOnly = !_devOnly;
        RenderList();
    }

    private void OnFilterChanged(object sender, TextChangedEventArgs e)
    {
        FilterPlaceholder.Visibility = string.IsNullOrEmpty(FilterBox.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;
        RenderList();
    }
}
