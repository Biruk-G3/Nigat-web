using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Nigat.Services;

namespace Nigat.Panels;

public partial class DownloadsPanel : UserControl, IPanel
{
    private enum DownloadsDisplayMode
    {
        List,
        Compact,
        Grid
    }

    private enum DownloadsSortMode
    {
        Newest,
        Name
    }

    private List<DownloadFileItem> _cached = [];
    private DownloadsDisplayMode _displayMode = DownloadsDisplayMode.List;
    private DownloadsSortMode _sortMode = DownloadsSortMode.Newest;

    public string Id => "downloads";
    public string TitleKey => "NavDownloads";
    public Geometry IconGeometry { get; } = Geometry.Parse("M12 3v12m0 0l-4-4m4 4l4-4M4 17v3h16v-3");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 370.0;
    public UIElement View => this;

    public DownloadsPanel()
    {
        InitializeComponent();
        RefreshFiles();
    }

    public void OnActivated() => RefreshFiles();
    public void OnDeactivated() { }
    public void RefreshLocalization() { }

    private void RefreshFiles()
    {
        _cached = DownloadsService.GetRecentDownloads(36);
        RenderList();
    }

    private void RenderList()
    {
        string q = FilterBox?.Text?.Trim() ?? string.Empty;
        FilterPlaceholder.Visibility = string.IsNullOrEmpty(q) ? Visibility.Visible : Visibility.Collapsed;

        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        Brush primary = (Brush)Application.Current.FindResource("NigatTextPrimaryBrush");
        Brush muted = (Brush)Application.Current.FindResource("NigatTextMutedBrush");
        Brush subtle = (Brush)Application.Current.FindResource("NigatPillInnerHighlightBrush");

        ListViewButton.BorderBrush = _displayMode == DownloadsDisplayMode.List ? gold : subtle;
        ListViewButton.Foreground = _displayMode == DownloadsDisplayMode.List ? gold : muted;
        CompactViewButton.BorderBrush = _displayMode == DownloadsDisplayMode.Compact ? gold : subtle;
        CompactViewButton.Foreground = _displayMode == DownloadsDisplayMode.Compact ? gold : muted;
        GridViewButton.BorderBrush = _displayMode == DownloadsDisplayMode.Grid ? gold : subtle;
        GridViewButton.Foreground = _displayMode == DownloadsDisplayMode.Grid ? gold : muted;
        SortButton.Content = _sortMode == DownloadsSortMode.Newest ? "Sort: Newest" : "Sort: Name";

        FilesHost.Children.Clear();
        IEnumerable<DownloadFileItem> query = string.IsNullOrEmpty(q)
            ? _cached
            : _cached.Where(f => f.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                              || f.Extension.Contains(q, StringComparison.OrdinalIgnoreCase));

        List<DownloadFileItem> list = _sortMode == DownloadsSortMode.Name
            ? query.OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase).ToList()
            : query.OrderByDescending(f => f.ModifiedAt).ToList();

        EmptyStateText.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (list.Count == 0)
        {
            return;
        }

        if (_displayMode == DownloadsDisplayMode.Grid)
        {
            var grid = new UniformGrid { Columns = 3 };
            foreach (DownloadFileItem f in list)
            {
                var card = new Border
                {
                    Padding = new Thickness(9, 8, 9, 8),
                    Margin = new Thickness(3),
                    CornerRadius = new CornerRadius(8),
                    Background = new SolidColorBrush(Color.FromArgb(14, 255, 255, 255)),
                    BorderBrush = new SolidColorBrush(Color.FromArgb(24, 255, 255, 255)),
                    BorderThickness = new Thickness(1)
                };

                var sp = new StackPanel();
                var topRow = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, 0, 5) };
                var extPill = new Border
                {
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(5, 1, 5, 1),
                    Background = new SolidColorBrush(Color.FromArgb(32, 255, 176, 32)),
                    Child = new TextBlock { Text = f.Extension, FontSize = 9, FontWeight = FontWeights.SemiBold, Foreground = gold }
                };
                var sizeText = new TextBlock { Text = f.SizeLabel, FontSize = 9, Foreground = muted, VerticalAlignment = VerticalAlignment.Center };
                DockPanel.SetDock(extPill, Dock.Left);
                DockPanel.SetDock(sizeText, Dock.Right);
                topRow.Children.Add(extPill);
                topRow.Children.Add(sizeText);

                sp.Children.Add(topRow);
                sp.Children.Add(new TextBlock
                {
                    Text = f.Name,
                    FontSize = 11,
                    FontWeight = FontWeights.Medium,
                    Foreground = primary,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(0, 0, 0, 6),
                    ToolTip = f.Name
                });

                var actions = new UniformGrid { Columns = 2 };
                var copyBtn = new Button
                {
                    Content = "Copy",
                    Style = (Style)Application.Current.FindResource("NigatNotchButtonStyle"),
                    FontSize = 9.5,
                    Padding = new Thickness(4, 2, 4, 2),
                    Margin = new Thickness(0, 0, 3, 0)
                };
                copyBtn.Click += (_, _) => Clipboard.SetText(f.FullPath);

                var openBtn = new Button
                {
                    Content = "Open",
                    Style = (Style)Application.Current.FindResource("NigatNotchButtonStyle"),
                    Foreground = gold,
                    FontSize = 9.5,
                    Padding = new Thickness(4, 2, 4, 2),
                    Margin = new Thickness(3, 0, 0, 0)
                };
                openBtn.Click += (_, _) => DownloadsService.OpenFile(f.FullPath);

                actions.Children.Add(copyBtn);
                actions.Children.Add(openBtn);
                sp.Children.Add(actions);

                card.Child = sp;
                grid.Children.Add(card);
            }
            FilesHost.Children.Add(grid);
            return;
        }

        bool compact = _displayMode == DownloadsDisplayMode.Compact;
        foreach (DownloadFileItem f in list)
        {
            var card = new Border
            {
                Padding = compact ? new Thickness(8, 3.5, 8, 3.5) : new Thickness(9, 6, 9, 6),
                Margin = new Thickness(0, 0, 0, compact ? 3 : 5),
                CornerRadius = new CornerRadius(7),
                Background = new SolidColorBrush(Color.FromArgb(14, 255, 255, 255))
            };
            var dock = new DockPanel { LastChildFill = true };

            var openBtn = new Button
            {
                Content = "Open",
                Style = (Style)Application.Current.FindResource("NigatNotchButtonStyle"),
                Foreground = gold,
                FontSize = compact ? 9.5 : 10,
                Padding = compact ? new Thickness(7, 1, 7, 1) : new Thickness(8, 2, 8, 2),
                Margin = new Thickness(6, 0, 0, 0)
            };
            openBtn.Click += (_, _) => DownloadsService.OpenFile(f.FullPath);

            var copyBtn = new Button
            {
                Content = compact ? "Path" : "Copy Path",
                Style = (Style)Application.Current.FindResource("NigatNotchButtonStyle"),
                FontSize = compact ? 9.5 : 10,
                Padding = compact ? new Thickness(7, 1, 7, 1) : new Thickness(8, 2, 8, 2),
                Margin = new Thickness(6, 0, 0, 0)
            };
            copyBtn.Click += (_, _) => Clipboard.SetText(f.FullPath);

            DockPanel.SetDock(openBtn, Dock.Right);
            DockPanel.SetDock(copyBtn, Dock.Right);
            dock.Children.Add(openBtn);
            dock.Children.Add(copyBtn);

            if (compact)
            {
                var row = new DockPanel { LastChildFill = true };
                var ext = new TextBlock
                {
                    Text = f.Extension,
                    FontSize = 9.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = gold,
                    Width = 42,
                    VerticalAlignment = VerticalAlignment.Center
                };
                var meta = new TextBlock
                {
                    Text = f.SizeLabel,
                    FontSize = 9.5,
                    Foreground = muted,
                    Margin = new Thickness(8, 0, 4, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                var name = new TextBlock
                {
                    Text = f.Name,
                    FontSize = 11,
                    Foreground = primary,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    VerticalAlignment = VerticalAlignment.Center
                };
                DockPanel.SetDock(ext, Dock.Left);
                DockPanel.SetDock(meta, Dock.Right);
                row.Children.Add(ext);
                row.Children.Add(meta);
                row.Children.Add(name);
                dock.Children.Add(row);
            }
            else
            {
                var info = new StackPanel();
                info.Children.Add(new TextBlock
                {
                    Text = f.Name,
                    FontSize = 11.5,
                    Foreground = primary,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                info.Children.Add(new TextBlock
                {
                    Text = $"{f.Extension} · {f.SizeLabel} · {f.ModifiedAt:MMM d HH:mm}",
                    FontSize = 9.5,
                    Foreground = muted
                });
                dock.Children.Add(info);
            }

            card.Child = dock;
            FilesHost.Children.Add(card);
        }
    }

    private void OnFilterChanged(object sender, TextChangedEventArgs e) => RenderList();
    private void OnRefreshClick(object sender, RoutedEventArgs e) => RefreshFiles();
    private void OnOpenFolderClick(object sender, RoutedEventArgs e) => DownloadsService.OpenDownloadsFolder();
    private void OnSetListViewClick(object sender, RoutedEventArgs e) { _displayMode = DownloadsDisplayMode.List; RenderList(); }
    private void OnSetCompactViewClick(object sender, RoutedEventArgs e) { _displayMode = DownloadsDisplayMode.Compact; RenderList(); }
    private void OnSetGridViewClick(object sender, RoutedEventArgs e) { _displayMode = DownloadsDisplayMode.Grid; RenderList(); }
    private void OnCycleSortClick(object sender, RoutedEventArgs e)
    {
        _sortMode = _sortMode == DownloadsSortMode.Newest ? DownloadsSortMode.Name : DownloadsSortMode.Newest;
        RenderList();
    }
}
