using System;
using System.IO;
using System.Threading.Tasks;
using Nigat.Services;
using Xunit;

namespace Nigat.Tests;

public sealed class TimerAndNotesTests
{
    [Fact]
    public void Countdown_CountsDownAndFiresCompletedWithTaskName()
    {
        var timer = new TimerService();
        timer.SelectKind(TimerKind.Countdown);
        timer.SetCountdownMinutes(1);
        timer.TaskName = "የኮድ ግምገማ";

        TimerCompletedEventArgs? completedArgs = null;
        timer.Completed += args => completedArgs = args;

        var t0 = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        timer.Start(t0);
        timer.Tick(t0.AddSeconds(30));

        Assert.True(timer.IsRunning);
        Assert.Equal("00:30", timer.FormatPillDisplay());
        Assert.Null(completedArgs);

        // Advance in 5-second ticks (clock-spike clamp is 5s per tick).
        for (int i = 1; i <= 6; i++)
        {
            timer.Tick(t0.AddSeconds(30 + (i * 5)));
        }

        Assert.False(timer.IsRunning);
        Assert.NotNull(completedArgs);
        Assert.Equal("የኮድ ግምገማ", completedArgs!.TaskName);
        Assert.Equal("00:00", timer.FormatPillDisplay());
    }

    [Fact]
    public void Stopwatch_AccumulatesAndResetsCleanly()
    {
        var timer = new TimerService();
        timer.SelectKind(TimerKind.Stopwatch);

        var t0 = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        timer.Start(t0);
        timer.Tick(t0.AddSeconds(5));
        timer.Tick(t0.AddSeconds(10));

        Assert.Equal("00:10", timer.FormatPillDisplay());
        timer.ResetCurrent();
        Assert.False(timer.IsRunning);
        Assert.Equal("00:00", timer.FormatPillDisplay());
    }

    [Fact]
    public void SimultaneousTimers_RunConcurrentlyAndIndependently()
    {
        var timer = new TimerService();
        timer.SetCountdownMinutes(2);

        var t0 = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        timer.Start(TimerKind.Pomodoro, t0);
        timer.Start(TimerKind.Countdown, t0);
        timer.Start(TimerKind.Stopwatch, t0);

        timer.Tick(t0.AddSeconds(5));
        timer.Tick(t0.AddSeconds(10));

        Assert.True(timer.IsPomodoroRunning);
        Assert.True(timer.IsCountdownRunning);
        Assert.True(timer.IsStopwatchRunning);
        Assert.Equal("24:50", timer.FormatTimerDisplay(TimerKind.Pomodoro));
        Assert.Equal("01:50", timer.FormatTimerDisplay(TimerKind.Countdown));
        Assert.Equal("00:10", timer.FormatTimerDisplay(TimerKind.Stopwatch));
        Assert.Contains("P 24:50", timer.FormatPillDisplay());
        Assert.Contains("C 01:50", timer.FormatPillDisplay());
        Assert.Contains("S 00:10", timer.FormatPillDisplay());
    }

    [Fact]
    public async Task NotesService_SavesAndLoadsAmharicUtf8Atomically()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "nigat-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var service = new NotesService(tempDir);
            const string sampleNote = "ንጋት ማስታወሻ\nDeploy build at 11:00 — አማርኛ UTF-8 ሙከራ";

            await service.SaveAtomicAsync(sampleNote);
            NotesDocument loaded = await service.LoadAsync();

            Assert.Equal(sampleNote, loaded.Content);
            Assert.False(File.Exists(service.StoragePath + ".tmp"));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }
}
