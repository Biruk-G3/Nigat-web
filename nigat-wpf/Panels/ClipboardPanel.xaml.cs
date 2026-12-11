using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Nigat.Services;

namespace Nigat.Panels;

public partial class ClipboardPanel : UserControl, IPanel
{
    private readonly ClipboardService _clipboardService;
    private string _filter = "all";
    private bool _privacyShieldActive;

    public string Id => "clipboard";
    public string TitleKey => "NavClipboard";
    public Geometry IconGeometry { get; } = Geometry.Parse("M9 3h6a1 1 0 0 1 1 1v1h3a1 1 0 0 1 1 1v14a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V6a1 1 0 0 1 1-1h3V4a1 1 0 0 1 1-1z");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 370.0;
    public UIElement View => this;

    public ClipboardPanel(ClipboardService clipboardService)
    {
        _clipboardService = clipboardService;
        InitializeComponent();
        _clipboardService.Changed += () => Dispatcher.BeginInvoke(RefreshDisplay);
        RefreshDisplay();
    }

    public void OnActivated() => RefreshDisplay();
    public void OnDeactivated() { }
    public void RefreshLocalization() { }

    public void SetPrivacyShield(bool active)
    {
        _privacyShieldActive = active;
        RefreshDisplay();
    }

    public void RefreshDisplay()
    {
        string q = SearchBox?.Text ?? string.Empty;
        SearchPlaceholder.Visibility = string.IsNullOrEmpty(q) ? Visibility.Visible : Visibility.Collapsed;

        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        Brush subtle = (Brush)Application.Current.FindResource("NigatPillInnerHighlightBrush");
        Brush primary = (Brush)Application.Current.FindResource("NigatTextPrimaryBrush");
        Brush muted = (Brush)Application.Current.FindResource("NigatTextMutedBrush");

        FilterAllBtn.BorderBrush = _filter == "all" ? gold : subtle;
        FilterTextBtn.BorderBrush = _filter == "text" ? gold : subtle;
        FilterLinksBtn.BorderBrush = _filter == "links" ? gold : subtle;

        EntriesHost.Children.Clear();
        IReadOnlyList<ClipboardEntry> list = _clipboardService.GetEntries(q, _filter);
        EmptyStateText.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        foreach (ClipboardEntry entry in list)
        {
            var card = new Border
            {
                Padding = new Thickness(9, 6, 9, 6),
                Margin = new Thickness(0, 0, 0, 5),
                CornerRadius = new CornerRadius(7),
                Background = new SolidColorBrush(Color.FromArgb(14, 255, 255, 255))
            };

            var dock = new DockPanel { LastChildFill = true };

            var copyBtn = new Button
            {
                Content = "Copy",
                Style = (Style)Application.Current.FindResource("NigatNotchButtonStyle"),
                Foreground = gold,
                FontSize = 10,
                Padding = new Thickness(8, 2, 8, 2),
                Margin = new Thickness(6, 0, 0, 0)
            };
            copyBtn.Click += (_, _) => _clipboardService.CopyEntry(entry.Text);

            var pinBtn = new Button
            {
                Content = entry.IsPinned ? "★" : "☆",
                Style = (Style)Application.Current.FindResource("NigatNotchButtonStyle"),
                Foreground = entry.IsPinned ? gold : muted,
                FontSize = 11,
                Padding = new Thickness(6, 2, 6, 2),
                Margin = new Thickness(6, 0, 0, 0)
            };
            pinBtn.Click += (_, _) => _clipboardService.TogglePin(entry.Id);

            var meta = new StackPanel();
            meta.Children.Add(new TextBlock
            {
                Text = _privacyShieldActive ? "•••• •••• (Privacy Shield active)" : entry.Preview,
                FontSize = 11.5,
                Foreground = primary,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            meta.Children.Add(new TextBlock
            {
                Text = $"{(entry.IsLink ? "Link" : "Text")} · {entry.TimeAgoLabel}",
                FontSize = 9.5,
                Foreground = muted
            });

            DockPanel.SetDock(copyBtn, Dock.Right);
            DockPanel.SetDock(pinBtn, Dock.Right);
            dock.Children.Add(copyBtn);
            dock.Children.Add(pinBtn);
            dock.Children.Add(meta);
            card.Child = dock;
            EntriesHost.Children.Add(card);
        }
    }

    private void OnSearchChanged(object sender, TextChangedEventArgs e) => RefreshDisplay();
    private void OnFilterAll(object sender, RoutedEventArgs e) { _filter = "all"; RefreshDisplay(); }
    private void OnFilterText(object sender, RoutedEventArgs e) { _filter = "text"; RefreshDisplay(); }
    private void OnFilterLinks(object sender, RoutedEventArgs e) { _filter = "links"; RefreshDisplay(); }
    private void OnClearUnpinned(object sender, RoutedEventArgs e) => _clipboardService.ClearUnpinned();
}
