using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Nigat.Localization;
using Nigat.Services;

namespace Nigat.Panels;

public partial class TimersPanel : UserControl, IPanel
{
    private readonly TimerService _timerService;

    public string Id => "timers";
    public string TitleKey => "DockTimers";
    public Geometry IconGeometry { get; } = Geometry.Parse("M12 22a9 9 0 1 0 0-18 9 9 0 0 0 0 18zm0-12v4l3 2M9 2h6");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 370.0;
    public UIElement View => this;

    public TimersPanel(TimerService timerService)
    {
        _timerService = timerService;
        InitializeComponent();
        RefreshDisplay();
    }

    public void OnActivated() => RefreshDisplay();

    public void OnDeactivated()
    {
    }

    public void RefreshLocalization() => RefreshDisplay();

    public void RefreshDisplay()
    {
        var loc = LocalizationService.Instance;
        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        Brush success = (Brush)Application.Current.FindResource("NigatStatusSuccessBrush");
        Brush subtle = (Brush)Application.Current.FindResource("NigatCardBorderBrush");
        Brush pillSubtle = (Brush)Application.Current.FindResource("NigatPillInnerHighlightBrush");

        PomodoroCard.BorderBrush = _timerService.IsPomodoroRunning ? gold : subtle;
        CountdownCard.BorderBrush = _timerService.IsCountdownRunning ? gold : subtle;
        StopwatchCard.BorderBrush = _timerService.IsStopwatchRunning ? success : subtle;

        FocusPhaseButton.Content = "25m";
        ShortBreakButton.Content = "5m";
        LongBreakButton.Content = "15m";

        FocusPhaseButton.BorderBrush = _timerService.PomodoroPhase == PomodoroPhase.Focus ? gold : pillSubtle;
        ShortBreakButton.BorderBrush = _timerService.PomodoroPhase == PomodoroPhase.ShortBreak ? gold : pillSubtle;
        LongBreakButton.BorderBrush = _timerService.PomodoroPhase == PomodoroPhase.LongBreak ? gold : pillSubtle;

        TaskPlaceholderText.Visibility = string.IsNullOrEmpty(TaskNameInput.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;

        PomodoroTimeText.Text = _timerService.FormatTimerDisplay(TimerKind.Pomodoro);
        CountdownTimeText.Text = _timerService.FormatTimerDisplay(TimerKind.Countdown);
        StopwatchTimeText.Text = _timerService.FormatTimerDisplay(TimerKind.Stopwatch);

        PomodoroStartBtn.Content = _timerService.IsPomodoroRunning ? loc.GetString("PauseLabel") : loc.GetString("StartLabel");
        CountdownStartBtn.Content = _timerService.IsCountdownRunning ? loc.GetString("PauseLabel") : loc.GetString("StartLabel");
        StopwatchStartBtn.Content = _timerService.IsStopwatchRunning ? loc.GetString("PauseLabel") : loc.GetString("StartLabel");

        int runningCount = (_timerService.IsPomodoroRunning ? 1 : 0)
                         + (_timerService.IsCountdownRunning ? 1 : 0)
                         + (_timerService.IsStopwatchRunning ? 1 : 0);

        TimerDisplayText.Text = _timerService.FormatPillDisplay();
        if (runningCount > 1)
        {
            ActiveKindBadge.Text = $"{runningCount} running";
        }
        else if (_timerService.IsPomodoroRunning || _timerService.HasPomodoroActivity)
        {
            ActiveKindBadge.Text = loc.GetString("PomodoroLabel");
        }
        else if (_timerService.IsCountdownRunning || _timerService.HasCountdownActivity)
        {
            ActiveKindBadge.Text = loc.GetString("CountdownLabel");
        }
        else if (_timerService.IsStopwatchRunning || _timerService.HasStopwatchActivity)
        {
            ActiveKindBadge.Text = loc.GetString("StopwatchLabel");
        }
        else
        {
            ActiveKindBadge.Text = "Ready";
        }
    }

    private void OnSelectFocusPhaseClick(object sender, RoutedEventArgs e)
    {
        _timerService.SelectPomodoroPhase(PomodoroPhase.Focus);
        RefreshDisplay();
    }

    private void OnSelectShortBreakClick(object sender, RoutedEventArgs e)
    {
        _timerService.SelectPomodoroPhase(PomodoroPhase.ShortBreak);
        RefreshDisplay();
    }

    private void OnSelectLongBreakClick(object sender, RoutedEventArgs e)
    {
        _timerService.SelectPomodoroPhase(PomodoroPhase.LongBreak);
        RefreshDisplay();
    }

    private void OnTaskNameChanged(object sender, TextChangedEventArgs e)
    {
        _timerService.TaskName = TaskNameInput.Text;
        TaskPlaceholderText.Visibility = string.IsNullOrEmpty(TaskNameInput.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void OnPomodoroStartClick(object sender, RoutedEventArgs e)
    {
        _timerService.ToggleStartPause(TimerKind.Pomodoro);
        RefreshDisplay();
    }

    private void OnPomodoroResetClick(object sender, RoutedEventArgs e)
    {
        _timerService.Reset(TimerKind.Pomodoro);
        RefreshDisplay();
    }

    private void OnPreset5Click(object sender, RoutedEventArgs e) { _timerService.SetCountdownMinutes(5); RefreshDisplay(); }
    private void OnPreset10Click(object sender, RoutedEventArgs e) { _timerService.SetCountdownMinutes(10); RefreshDisplay(); }
    private void OnPreset25Click(object sender, RoutedEventArgs e) { _timerService.SetCountdownMinutes(25); RefreshDisplay(); }
    private void OnMinus1Click(object sender, RoutedEventArgs e) { _timerService.AdjustCountdownMinutes(-1); RefreshDisplay(); }
    private void OnPlus1Click(object sender, RoutedEventArgs e) { _timerService.AdjustCountdownMinutes(1); RefreshDisplay(); }

    private void OnCountdownStartClick(object sender, RoutedEventArgs e)
    {
        _timerService.ToggleStartPause(TimerKind.Countdown);
        RefreshDisplay();
    }

    private void OnCountdownResetClick(object sender, RoutedEventArgs e)
    {
        _timerService.Reset(TimerKind.Countdown);
        RefreshDisplay();
    }

    private void OnStopwatchStartClick(object sender, RoutedEventArgs e)
    {
        _timerService.ToggleStartPause(TimerKind.Stopwatch);
        RefreshDisplay();
    }

    private void OnStopwatchResetClick(object sender, RoutedEventArgs e)
    {
        _timerService.Reset(TimerKind.Stopwatch);
        RefreshDisplay();
    }
}
