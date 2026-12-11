using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Nigat.Services;

namespace Nigat.Panels;

public partial class SnippetsPanel : UserControl, IPanel
{
    private readonly WorkspaceDataService _workspaceData;

    public string Id => "snippets";
    public string TitleKey => "NavSnippets";
    public Geometry IconGeometry { get; } = Geometry.Parse("M13 3L4 14h7v7l9-11h-7V3z");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 370.0;
    public UIElement View => this;

    public SnippetsPanel(WorkspaceDataService workspaceData)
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
        SnippetsHost.Children.Clear();
        EmptyStateText.Visibility = _workspaceData.Snippets.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        Brush primary = (Brush)Application.Current.FindResource("NigatTextPrimaryBrush");
        Brush muted = (Brush)Application.Current.FindResource("NigatTextMutedBrush");

        foreach (TextSnippetItem s in _workspaceData.Snippets)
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
            copyBtn.Click += (_, _) => Clipboard.SetText(s.Content);

            var delBtn = new Button
            {
                Content = "✕",
                Style = (Style)Application.Current.FindResource("NigatNotchButtonStyle"),
                Foreground = muted,
                FontSize = 10,
                Padding = new Thickness(6, 2, 6, 2),
                Margin = new Thickness(6, 0, 0, 0)
            };
            delBtn.Click += (_, _) => _workspaceData.RemoveSnippet(s.Id);

            var info = new StackPanel();
            info.Children.Add(new TextBlock { Text = s.Trigger, FontSize = 11.5, FontWeight = FontWeights.SemiBold, Foreground = gold });
            info.Children.Add(new TextBlock { Text = s.Content, FontSize = 10.5, Foreground = primary, TextTrimming = TextTrimming.CharacterEllipsis });

            DockPanel.SetDock(delBtn, Dock.Right);
            DockPanel.SetDock(copyBtn, Dock.Right);
            dock.Children.Add(delBtn);
            dock.Children.Add(copyBtn);
            dock.Children.Add(info);
            card.Child = dock;
            SnippetsHost.Children.Add(card);
        }
    }

    private void OnInputChanged(object sender, TextChangedEventArgs e)
    {
        TriggerHint.Visibility = string.IsNullOrEmpty(TriggerBox.Text) ? Visibility.Visible : Visibility.Collapsed;
        ContentHint.Visibility = string.IsNullOrEmpty(ContentBox.Text) ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnSaveSnippetClick(object sender, RoutedEventArgs e)
    {
        _workspaceData.SaveSnippet(TriggerBox.Text, ContentBox.Text);
        TriggerBox.Text = string.Empty;
        ContentBox.Text = string.Empty;
    }
}
