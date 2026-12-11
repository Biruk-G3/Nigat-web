using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Nigat.Services;

namespace Nigat.Panels;

public partial class LinksPanel : UserControl, IPanel
{
    private readonly WorkspaceDataService _workspaceData;

    public string Id => "links";
    public string TitleKey => "NavLinks";
    public Geometry IconGeometry { get; } = Geometry.Parse("M10 13a5 5 0 0 0 7.5.5l2.5-2.5a5 5 0 0 0-7-7l-1.5 1.5M14 11a5 5 0 0 0-7.5-.5L4 13a5 5 0 0 0 7 7l1.5-1.5");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 370.0;
    public UIElement View => this;

    public LinksPanel(WorkspaceDataService workspaceData)
    {
        _workspaceData = workspaceData;
        InitializeComponent();
        _workspaceData.Changed += () => Dispatcher.BeginInvoke(RefreshDisplay);
        RefreshDisplay();
    }

    public void OnActivated() => RefreshDisplay();
    public void OnDeactivated() { }
    public void RefreshLocalization() { }

    public void RefreshDisplay()
    {
        LinksHost.Children.Clear();
        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        Brush primary = (Brush)Application.Current.FindResource("NigatTextPrimaryBrush");
        Brush muted = (Brush)Application.Current.FindResource("NigatTextMutedBrush");

        foreach (QuickLinkItem link in _workspaceData.Links)
        {
            var card = new Border
            {
                Width = 192,
                Margin = new Thickness(0, 0, 8, 8),
                Padding = new Thickness(10, 8, 10, 8),
                CornerRadius = new CornerRadius(9),
                Background = new SolidColorBrush(Color.FromArgb(16, 255, 255, 255)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(24, 255, 255, 255)),
                BorderThickness = new Thickness(1)
            };

            var dock = new DockPanel { LastChildFill = false };
            var del = new Button
            {
                Content = "✕",
                Style = (Style)Application.Current.FindResource("NigatNotchButtonStyle"),
                FontSize = 9.5,
                Foreground = muted,
                Padding = new Thickness(5, 1, 5, 1)
            };
            del.Click += (_, _) => _workspaceData.RemoveQuickLink(link.Id);

            var openBtn = new Button
            {
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand,
                HorizontalContentAlignment = HorizontalAlignment.Left
            };
            var stack = new StackPanel();
            stack.Children.Add(new TextBlock { Text = link.Title, FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = primary });
            stack.Children.Add(new TextBlock { Text = link.Url.Replace("https://", string.Empty), FontSize = 9.5, Foreground = gold, TextTrimming = TextTrimming.CharacterEllipsis });
            openBtn.Content = stack;
            openBtn.Click += (_, _) => OpenUrl(link.Url);

            DockPanel.SetDock(del, Dock.Right);
            dock.Children.Add(del);
            dock.Children.Add(openBtn);
            card.Child = dock;
            LinksHost.Children.Add(card);
        }
    }

    private static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
        }
    }

    private void OnInputChanged(object sender, TextChangedEventArgs e)
    {
        TitleHint.Visibility = string.IsNullOrEmpty(TitleBox.Text) ? Visibility.Visible : Visibility.Collapsed;
        UrlHint.Visibility = string.IsNullOrEmpty(UrlBox.Text) ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnAddLinkClick(object sender, RoutedEventArgs e)
    {
        _workspaceData.AddQuickLink(TitleBox.Text, UrlBox.Text);
        TitleBox.Text = string.Empty;
        UrlBox.Text = string.Empty;
    }
}
