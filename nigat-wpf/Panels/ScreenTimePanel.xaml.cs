using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Nigat.Services;

namespace Nigat.Panels;

public partial class ScreenTimePanel : UserControl, IPanel
{
    private readonly ScreenTimeService _screenTimeService;

    public string Id => "screentime";
    public string TitleKey => "NavScreenTime";
    public Geometry IconGeometry { get; } = Geometry.Parse("M4 5h16v11H4V5zm4 14h8M12 16v3");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 370.0;
    public UIElement View => this;

    public ScreenTimePanel(ScreenTimeService screenTimeService)
    {
        _screenTimeService = screenTimeService;
        InitializeComponent();
        _screenTimeService.Updated += () => Dispatcher.BeginInvoke(RefreshDisplay);
        RefreshDisplay();
    }

    public void OnActivated() => RefreshDisplay();
    public void OnDeactivated() { }
    public void RefreshLocalization() { }

    public void RefreshDisplay()
    {
        int totalSec = _screenTimeService.TotalTodaySeconds;
        TotalTimeText.Text = ScreenTimeService.FormatDuration(totalSec);
        SessionsCountText.Text = $"{_screenTimeService.SessionCount} switches";

        AppsHost.Children.Clear();
        List<AppUsageEntry> top = _screenTimeService.GetTopApps(8);
        EmptyStateText.Visibility = top.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        Brush primary = (Brush)Application.Current.FindResource("NigatTextPrimaryBrush");
        Brush muted = (Brush)Application.Current.FindResource("NigatTextMutedBrush");

        foreach (AppUsageEntry app in top)
        {
            double pct = totalSec > 0 ? Math.Clamp((double)app.TotalSeconds / totalSec, 0.0, 1.0) : 0.0;
            var container = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };

            var header = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, 0, 3) };
            header.Children.Add(new TextBlock { Text = app.AppName, FontSize = 11.5, Foreground = primary });
            var right = new TextBlock
            {
                Text = $"{ScreenTimeService.FormatDuration(app.TotalSeconds)} ({(int)Math.Round(pct * 100)}%)",
                FontSize = 10.5,
                Foreground = muted
            };
            DockPanel.SetDock(right, Dock.Right);
            header.Children.Add(right);

            var track = new Grid { Height = 6 };
            track.Children.Add(new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(24, 255, 255, 255)),
                CornerRadius = new CornerRadius(3)
            });
            track.Children.Add(new Border
            {
                Background = gold,
                CornerRadius = new CornerRadius(3),
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 580.0 * pct
            });

            container.Children.Add(header);
            container.Children.Add(track);
            AppsHost.Children.Add(container);
        }
    }
}
