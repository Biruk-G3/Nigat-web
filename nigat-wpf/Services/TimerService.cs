using System;
using System.Collections.Generic;

namespace Nigat.Services;

public enum TimerKind
{
    Pomodoro,
    Countdown,
    Stopwatch
}

public enum PomodoroPhase
{
    Focus,
    ShortBreak,
    LongBreak
}

public sealed record TimerCompletedEventArgs(TimerKind Kind, PomodoroPhase? Phase, string TaskName);

/// <summary>
/// Pure-C# simultaneous timer engine supporting independent Pomodoro, Countdown, and Stopwatch clocks
/// running concurrently at the same time. Driven deterministically by Tick(utcNow) calls.
/// </summary>
public sealed class TimerService
{
    public const int PomodoroFocusSeconds = 25 * 60;
    public const int PomodoroShortBreakSeconds = 5 * 60;
    public const int PomodoroLongBreakSeconds = 15 * 60;

    private DateTime _lastTickUtc;
    private bool _hasTickBaseline;

    public TimerKind Kind { get; private set; } = TimerKind.Pomodoro;
    public PomodoroPhase PomodoroPhase { get; private set; } = PomodoroPhase.Focus;
    public string TaskName { get; set; } = string.Empty;

    public bool IsPomodoroRunning { get; private set; }
    public bool IsCountdownRunning { get; private set; }
    public bool IsStopwatchRunning { get; private set; }

    public TimeSpan PomodoroRemaining { get; private set; } = TimeSpan.FromSeconds(PomodoroFocusSeconds);
    public TimeSpan ConfiguredCountdown { get; private set; } = TimeSpan.FromMinutes(10);
    public TimeSpan CountdownRemaining { get; private set; } = TimeSpan.FromMinutes(10);
    public TimeSpan StopwatchElapsed { get; private set; } = TimeSpan.Zero;

    public bool IsRunning => Kind switch
    {
        TimerKind.Pomodoro => IsPomodoroRunning,
        TimerKind.Countdown => IsCountdownRunning,
        _ => IsStopwatchRunning
    };

    public bool IsAnyRunning => IsPomodoroRunning || IsCountdownRunning || IsStopwatchRunning;

    public TimeSpan Remaining => Kind switch
    {
        TimerKind.Pomodoro => PomodoroRemaining,
        TimerKind.Countdown => CountdownRemaining,
        _ => TimeSpan.Zero
    };

    public event Action? StateChanged;
    public event Action<TimerCompletedEventArgs>? Completed;

    public bool HasPomodoroActivity => IsPomodoroRunning || PomodoroRemaining < GetInitialPomodoroDuration();
    public bool HasCountdownActivity => IsCountdownRunning || CountdownRemaining < ConfiguredCountdown;
    public bool HasStopwatchActivity => IsStopwatchRunning || StopwatchElapsed > TimeSpan.Zero;

    public bool HasActivePillReadout => HasPomodoroActivity || HasCountdownActivity || HasStopwatchActivity;

    public TimeSpan GetInitialPomodoroDuration() => PomodoroPhase switch
    {
        PomodoroPhase.Focus => TimeSpan.FromSeconds(PomodoroFocusSeconds),
        PomodoroPhase.ShortBreak => TimeSpan.FromSeconds(PomodoroShortBreakSeconds),
        _ => TimeSpan.FromSeconds(PomodoroLongBreakSeconds)
    };

    public TimeSpan GetInitialDurationForCurrentMode() => Kind switch
    {
        TimerKind.Pomodoro => GetInitialPomodoroDuration(),
        TimerKind.Countdown => ConfiguredCountdown,
        _ => TimeSpan.Zero
    };

    /// <summary>
    /// Selects the highlighted primary timer without stopping any other running timers.
    /// </summary>
    public void SelectKind(TimerKind kind)
    {
        if (Kind == kind)
        {
            return;
        }

        Kind = kind;
        StateChanged?.Invoke();
    }

    public void SelectPomodoroPhase(PomodoroPhase phase)
    {
        Kind = TimerKind.Pomodoro;
        PomodoroPhase = phase;
        IsPomodoroRunning = false;
        PomodoroRemaining = GetInitialPomodoroDuration();
        StateChanged?.Invoke();
    }

    public void SetCountdownMinutes(int minutes)
    {
        int clamped = Math.Clamp(minutes, 1, 180);
        ConfiguredCountdown = TimeSpan.FromMinutes(clamped);
        if (!IsCountdownRunning)
        {
            CountdownRemaining = ConfiguredCountdown;
        }
        StateChanged?.Invoke();
    }

    public void AdjustCountdownMinutes(int deltaMinutes)
    {
        int currentMinutes = (int)Math.Round(ConfiguredCountdown.TotalMinutes);
        SetCountdownMinutes(currentMinutes + deltaMinutes);
    }

    public void Start(DateTime? utcNow = null) => Start(Kind, utcNow);

    public void Start(TimerKind targetKind, DateTime? utcNow = null)
    {
        Kind = targetKind;
        switch (targetKind)
        {
            case TimerKind.Pomodoro:
                if (IsPomodoroRunning) return;
                if (PomodoroRemaining <= TimeSpan.Zero) PomodoroRemaining = GetInitialPomodoroDuration();
                IsPomodoroRunning = true;
                break;

            case TimerKind.Countdown:
                if (IsCountdownRunning) return;
                if (CountdownRemaining <= TimeSpan.Zero) CountdownRemaining = ConfiguredCountdown;
                IsCountdownRunning = true;
                break;

            case TimerKind.Stopwatch:
                if (IsStopwatchRunning) return;
                IsStopwatchRunning = true;
                break;
        }

        DateTime now = utcNow ?? DateTime.UtcNow;
        if (!_hasTickBaseline || !IsAnyRunningExcept(targetKind))
        {
            _lastTickUtc = now;
            _hasTickBaseline = true;
        }
        StateChanged?.Invoke();
    }

    private bool IsAnyRunningExcept(TimerKind targetKind) => targetKind switch
    {
        TimerKind.Pomodoro => IsCountdownRunning || IsStopwatchRunning,
        TimerKind.Countdown => IsPomodoroRunning || IsStopwatchRunning,
        _ => IsPomodoroRunning || IsCountdownRunning
    };

    public void Pause() => Pause(Kind);

    public void Pause(TimerKind targetKind)
    {
        bool changed = false;
        switch (targetKind)
        {
            case TimerKind.Pomodoro when IsPomodoroRunning:
                IsPomodoroRunning = false;
                changed = true;
                break;
            case TimerKind.Countdown when IsCountdownRunning:
                IsCountdownRunning = false;
                changed = true;
                break;
            case TimerKind.Stopwatch when IsStopwatchRunning:
                IsStopwatchRunning = false;
                changed = true;
                break;
        }

        if (!IsAnyRunning)
        {
            _hasTickBaseline = false;
        }

        if (changed)
        {
            StateChanged?.Invoke();
        }
    }

    public void ToggleStartPause(DateTime? utcNow = null) => ToggleStartPause(Kind, utcNow);

    public void ToggleStartPause(TimerKind targetKind, DateTime? utcNow = null)
    {
        bool running = targetKind switch
        {
            TimerKind.Pomodoro => IsPomodoroRunning,
            TimerKind.Countdown => IsCountdownRunning,
            _ => IsStopwatchRunning
        };

        if (running) Pause(targetKind);
        else Start(targetKind, utcNow);
    }

    public void ResetCurrent() => Reset(Kind);

    public void Reset(TimerKind targetKind)
    {
        switch (targetKind)
        {
            case TimerKind.Pomodoro:
                IsPomodoroRunning = false;
                PomodoroRemaining = GetInitialPomodoroDuration();
                break;
            case TimerKind.Countdown:
                IsCountdownRunning = false;
                CountdownRemaining = ConfiguredCountdown;
                break;
            case TimerKind.Stopwatch:
                IsStopwatchRunning = false;
                StopwatchElapsed = TimeSpan.Zero;
                break;
        }

        if (!IsAnyRunning)
        {
            _hasTickBaseline = false;
        }
        StateChanged?.Invoke();
    }

    public void Tick(DateTime? utcNow = null)
    {
        if (!IsAnyRunning)
        {
            return;
        }

        DateTime now = utcNow ?? DateTime.UtcNow;
        if (!_hasTickBaseline)
        {
            _lastTickUtc = now;
            _hasTickBaseline = true;
            return;
        }

        TimeSpan delta = now - _lastTickUtc;
        _lastTickUtc = now;

        if (delta <= TimeSpan.Zero)
        {
            return;
        }

        if (delta > TimeSpan.FromSeconds(30))
        {
            delta = TimeSpan.FromSeconds(5);
        }

        var completedEvents = new List<TimerCompletedEventArgs>(2);

        if (IsStopwatchRunning)
        {
            StopwatchElapsed += delta;
        }

        if (IsPomodoroRunning)
        {
            PomodoroRemaining -= delta;
            if (PomodoroRemaining <= TimeSpan.Zero)
            {
                PomodoroRemaining = TimeSpan.Zero;
                IsPomodoroRunning = false;
                completedEvents.Add(new TimerCompletedEventArgs(TimerKind.Pomodoro, PomodoroPhase, TaskName.Trim()));
            }
        }

        if (IsCountdownRunning)
        {
            CountdownRemaining -= delta;
            if (CountdownRemaining <= TimeSpan.Zero)
            {
                CountdownRemaining = TimeSpan.Zero;
                IsCountdownRunning = false;
                completedEvents.Add(new TimerCompletedEventArgs(TimerKind.Countdown, null, TaskName.Trim()));
            }
        }

        if (!IsAnyRunning)
        {
            _hasTickBaseline = false;
        }

        StateChanged?.Invoke();
        foreach (TimerCompletedEventArgs args in completedEvents)
        {
            Completed?.Invoke(args);
        }
    }

    public static string FormatDuration(TimeSpan value, bool isStopwatch)
    {
        int totalSeconds = isStopwatch
            ? (int)Math.Floor(value.TotalSeconds)
            : (int)Math.Ceiling(value.TotalSeconds);
        totalSeconds = Math.Max(0, totalSeconds);

        int hours = totalSeconds / 3600;
        int minutes = (totalSeconds % 3600) / 60;
        int seconds = totalSeconds % 60;

        return hours > 0
            ? $"{hours}:{minutes:D2}:{seconds:D2}"
            : $"{minutes:D2}:{seconds:D2}";
    }

    public string FormatTimerDisplay(TimerKind kind) => kind switch
    {
        TimerKind.Pomodoro => FormatDuration(PomodoroRemaining, isStopwatch: false),
        TimerKind.Countdown => FormatDuration(CountdownRemaining, isStopwatch: false),
        _ => FormatDuration(StopwatchElapsed, isStopwatch: true)
    };

    public string FormatPillDisplay()
    {
        var activeParts = new List<string>(3);
        if (HasPomodoroActivity) activeParts.Add(FormatDuration(PomodoroRemaining, false));
        if (HasCountdownActivity) activeParts.Add(FormatDuration(CountdownRemaining, false));
        if (HasStopwatchActivity) activeParts.Add(FormatDuration(StopwatchElapsed, true));

        if (activeParts.Count <= 1)
        {
            if (activeParts.Count == 1)
            {
                return activeParts[0];
            }
            return FormatTimerDisplay(Kind);
        }

        var labeled = new List<string>(3);
        if (HasPomodoroActivity) labeled.Add($"P {FormatDuration(PomodoroRemaining, false)}");
        if (HasCountdownActivity) labeled.Add($"C {FormatDuration(CountdownRemaining, false)}");
        if (HasStopwatchActivity) labeled.Add($"S {FormatDuration(StopwatchElapsed, true)}");
        return string.Join(" · ", labeled);
    }
}
