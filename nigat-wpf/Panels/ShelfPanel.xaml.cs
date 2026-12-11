using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using Nigat.Services;

namespace Nigat.Panels;

public partial class ShelfPanel : UserControl, IPanel
{
    private readonly ShelfService _shelfService;

    public string Id => "shelf";
    public string TitleKey => "NavShelf";
    public Geometry IconGeometry { get; } = Geometry.Parse("M4 17l2-10h12l2 10H4zm0 0h16v3H4v-3z");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 370.0;
    public UIElement View => this;

    public ShelfPanel(ShelfService shelfService)
    {
        _shelfService = shelfService;
        InitializeComponent();
        _shelfService.Changed += () => Dispatcher.BeginInvoke(RefreshDisplay);
        RefreshDisplay();
    }

    public void OnActivated() => RefreshDisplay();
    public void OnDeactivated() { }
    public void RefreshLocalization() { }

    public void RefreshDisplay()
    {
        ShelfHost.Children.Clear();
        EmptyStatePanel.Visibility = _shelfService.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        Brush primary = (Brush)Application.Current.FindResource("NigatTextPrimaryBrush");
        Brush muted = (Brush)Application.Current.FindResource("NigatTextMutedBrush");

        foreach (ShelfFileItem item in _shelfService.Items)
        {
            var card = new Border
            {
                Padding = new Thickness(9, 6, 9, 6),
                Margin = new Thickness(0, 0, 0, 5),
                CornerRadius = new CornerRadius(7),
                Background = new SolidColorBrush(Color.FromArgb(14, 255, 255, 255))
            };
            var dock = new DockPanel { LastChildFill = true };

            var openBtn = new Button
            {
                Content = "Open",
                Style = (Style)Application.Current.FindResource("NigatNotchButtonStyle"),
                Foreground = gold,
                FontSize = 10,
                Padding = new Thickness(8, 2, 8, 2),
                Margin = new Thickness(6, 0, 0, 0)
            };
            openBtn.Click += (_, _) => DownloadsService.OpenFile(item.FullPath);

            var copyBtn = new Button
            {
                Content = "Copy Path",
                Style = (Style)Application.Current.FindResource("NigatNotchButtonStyle"),
                FontSize = 10,
                Padding = new Thickness(8, 2, 8, 2),
                Margin = new Thickness(6, 0, 0, 0)
            };
            copyBtn.Click += (_, _) => Clipboard.SetText(item.FullPath);

            var removeBtn = new Button
            {
                Content = "✕",
                Style = (Style)Application.Current.FindResource("NigatNotchButtonStyle"),
                FontSize = 10,
                Foreground = muted,
                Padding = new Thickness(6, 2, 6, 2),
                Margin = new Thickness(6, 0, 0, 0)
            };
            removeBtn.Click += (_, _) => _shelfService.Remove(item.FullPath);

            var info = new StackPanel();
            info.Children.Add(new TextBlock
            {
                Text = item.FileName,
                FontSize = 11.5,
                Foreground = primary,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            info.Children.Add(new TextBlock
            {
                Text = $"{item.SizeLabel} · {item.FullPath}",
                FontSize = 9.5,
                Foreground = muted,
                TextTrimming = TextTrimming.CharacterEllipsis
            });

            DockPanel.SetDock(removeBtn, Dock.Right);
            DockPanel.SetDock(openBtn, Dock.Right);
            DockPanel.SetDock(copyBtn, Dock.Right);
            dock.Children.Add(removeBtn);
            dock.Children.Add(openBtn);
            dock.Children.Add(copyBtn);
            dock.Children.Add(info);
            card.Child = dock;
            ShelfHost.Children.Add(card);
        }
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnFileDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop) && e.Data.GetData(DataFormats.FileDrop) is string[] files)
        {
            _shelfService.AddPaths(files);
        }
    }

    private void OnAddFilesClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Multiselect = true };
        if (dialog.ShowDialog() == true)
        {
            _shelfService.AddPaths(dialog.FileNames);
        }
    }

    private void OnClearAllClick(object sender, RoutedEventArgs e) => _shelfService.Clear();
}
