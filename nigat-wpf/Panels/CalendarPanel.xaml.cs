using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Nigat.Core;
using Nigat.Localization;
using Nigat.Services;

namespace Nigat.Panels;

public partial class CalendarPanel : UserControl, IPanel
{
    private readonly EthiopianCalendarService _calendarService;
    private readonly WorkspaceDataService _workspaceData;
    private DateTime _viewMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);

    public string Id => "calendar";
    public string TitleKey => "NavCalendar";
    public Geometry IconGeometry { get; } = Geometry.Parse("M3 5h18v15H3V5zm0 4h18M8 3v4M16 3v4");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 370.0;
    public UIElement View => this;

    public CalendarPanel(EthiopianCalendarService calendarService, WorkspaceDataService workspaceData)
    {
        _calendarService = calendarService;
        _workspaceData = workspaceData;
        InitializeComponent();
        _workspaceData.Changed += () => Dispatcher.BeginInvoke(RebuildReminders);
        RefreshDisplay();
    }

    public void OnActivated() => RefreshDisplay();
    public void OnDeactivated() { }
    public void RefreshLocalization() => RefreshDisplay();

    public void RefreshDisplay()
    {
        var loc = LocalizationService.Instance;
        bool amharic = loc.IsAmharic;
        string eraSuffix = loc.GetString("EthiopianEraSuffix");
        DateTime today = DateTime.Today;
        EthiopianDate todayEth = EthiopianCalendarService.ToEthiopian(today);
        EthHeaderText.Text = EthiopianCalendarService.FormatEthiopianDate(todayEth, amharic, eraSuffix);
        GregHeaderText.Text = _viewMonth.ToString("MMMM yyyy", CultureInfo.InvariantCulture);

        HolidayOccurrence? upcoming = _calendarService.GetUpcomingHoliday(today);
        if (upcoming is not null)
        {
            int daysAway = (upcoming.GregorianDate.Date - today).Days;
            string name = amharic ? upcoming.NameAm : upcoming.NameEn;
            string when = daysAway == 0 ? loc.GetString("TodayLabel") : loc.Format("InDaysLabel", daysAway);
            HolidayFooterText.Text = $"★ {name} · {when}";
        }
        else
        {
            HolidayFooterText.Text = "Ethiopian Calendar synced";
        }

        BuildCalendarGrid(amharic, eraSuffix);
        RebuildReminders();
    }

    private void BuildCalendarGrid(bool amharic, string eraSuffix)
    {
        DaysGrid.Children.Clear();
        int firstOffset = (int)_viewMonth.DayOfWeek;
        int daysInMonth = DateTime.DaysInMonth(_viewMonth.Year, _viewMonth.Month);
        DateTime today = DateTime.Today;

        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        Brush primary = (Brush)Application.Current.FindResource("NigatTextPrimaryBrush");
        Brush muted = (Brush)Application.Current.FindResource("NigatTextMutedBrush");

        for (int i = 0; i < 42; i++)
        {
            int dayNum = i - firstOffset + 1;
            if (dayNum < 1 || dayNum > daysInMonth)
            {
                DaysGrid.Children.Add(new Border());
                continue;
            }

            DateTime cellDate = new(_viewMonth.Year, _viewMonth.Month, dayNum);
            EthiopianDate eth = EthiopianCalendarService.ToEthiopian(cellDate);
            bool isToday = cellDate == today;

            var cell = new Border
            {
                Margin = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Background = isToday ? new SolidColorBrush(Color.FromArgb(40, 255, 176, 32)) : Brushes.Transparent,
                BorderBrush = isToday ? gold : Brushes.Transparent,
                BorderThickness = new Thickness(1)
            };

            var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(new TextBlock
            {
                Text = dayNum.ToString(CultureInfo.InvariantCulture),
                FontSize = 10.5,
                FontWeight = isToday ? FontWeights.Bold : FontWeights.SemiBold,
                Foreground = isToday ? gold : primary,
                HorizontalAlignment = HorizontalAlignment.Center
            });
            sp.Children.Add(new TextBlock
            {
                Text = eth.Day.ToString(CultureInfo.InvariantCulture),
                FontSize = 8,
                Foreground = muted,
                HorizontalAlignment = HorizontalAlignment.Center
            });

            cell.ToolTip = EthiopianCalendarService.FormatEthiopianDate(eth, amharic, eraSuffix);
            cell.Child = sp;
            DaysGrid.Children.Add(cell);
        }
    }

    private void RebuildReminders()
    {
        RemindersHost.Children.Clear();
        Brush primary = (Brush)Application.Current.FindResource("NigatTextPrimaryBrush");
        Brush muted = (Brush)Application.Current.FindResource("NigatTextMutedBrush");
        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");

        if (_workspaceData.Reminders.Count == 0)
        {
            RemindersHost.Children.Add(new TextBlock
            {
                Text = "No reminders yet. Add one above to swell the notch when due.",
                FontSize = 11,
                Foreground = muted,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 12, 0, 0)
            });
            return;
        }

        foreach (ReminderItem r in _workspaceData.Reminders)
        {
            var card = new Border
            {
                Padding = new Thickness(8, 6, 8, 6),
                Margin = new Thickness(0, 0, 0, 5),
                CornerRadius = new CornerRadius(7),
                Background = new SolidColorBrush(Color.FromArgb(14, 255, 255, 255))
            };
            var dock = new DockPanel { LastChildFill = false };
            var check = new Button
            {
                Content = r.IsCompleted ? "✓" : "○",
                Style = (Style)Application.Current.FindResource("NigatNotchButtonStyle"),
                Foreground = r.IsCompleted ? gold : muted,
                Padding = new Thickness(5, 1, 5, 1),
                Margin = new Thickness(0, 0, 8, 0),
                FontSize = 10
            };
            check.Click += (_, _) => _workspaceData.ToggleReminderComplete(r.Id);

            var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            info.Children.Add(new TextBlock
            {
                Text = r.Title,
                FontSize = 11.5,
                Foreground = r.IsCompleted ? muted : primary,
                TextDecorations = r.IsCompleted ? TextDecorations.Strikethrough : null
            });
            info.Children.Add(new TextBlock
            {
                Text = $"Due {r.DueAtUtc.ToLocalTime():HH:mm}",
                FontSize = 9.5,
                Foreground = muted
            });

            var del = new Button
            {
                Content = "✕",
                Style = (Style)Application.Current.FindResource("NigatNotchButtonStyle"),
                Padding = new Thickness(5, 1, 5, 1),
                FontSize = 9.5,
                Foreground = muted
            };
            del.Click += (_, _) => _workspaceData.RemoveReminder(r.Id);

            DockPanel.SetDock(check, Dock.Left);
            DockPanel.SetDock(del, Dock.Right);
            dock.Children.Add(check);
            dock.Children.Add(del);
            dock.Children.Add(info);
            card.Child = dock;
            RemindersHost.Children.Add(card);
        }
    }

    private void OnPrevMonthClick(object sender, RoutedEventArgs e)
    {
        _viewMonth = _viewMonth.AddMonths(-1);
        RefreshDisplay();
    }

    private void OnNextMonthClick(object sender, RoutedEventArgs e)
    {
        _viewMonth = _viewMonth.AddMonths(1);
        RefreshDisplay();
    }

    private void OnTodayClick(object sender, RoutedEventArgs e)
    {
        _viewMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        RefreshDisplay();
    }

    private void OnReminderInputChanged(object sender, TextChangedEventArgs e)
    {
        ReminderPlaceholder.Visibility = string.IsNullOrEmpty(ReminderInput.Text) ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnAddReminderClick(object sender, RoutedEventArgs e)
    {
        string text = ReminderInput.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(text)) return;

        int mins = 15;
        if (DueCombo.SelectedItem is ComboBoxItem cbi && int.TryParse(cbi.Tag?.ToString(), out int parsed))
        {
            mins = parsed;
        }
        _workspaceData.AddReminder(text, mins);
        ReminderInput.Text = string.Empty;
    }
}
