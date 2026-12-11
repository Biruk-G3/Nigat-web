using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace Nigat.Services;

public sealed record AppUsageEntry(string AppName, int TotalSeconds);

/// <summary>
/// Tracks genuine local foreground window time while Nigat is running using Win32 GetForegroundWindow,
/// persisting daily totals atomically to %APPDATA%\Nigat\screentime.json.
/// </summary>
public sealed class ScreenTimeService
{
    private sealed class DailyLog
    {
        public string DateKey { get; set; } = string.Empty;
        public int FocusSessions { get; set; }
        public Dictionary<string, int> AppSeconds { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    private readonly string _filePath;
    private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };
    private DailyLog _log = new();
    private string _lastApp = string.Empty;
    private int _ticksSinceSave;

    public int TotalTodaySeconds => _log.AppSeconds.Values.Sum();
    public int SessionCount => _log.FocusSessions;

    public event Action? Updated;

    public ScreenTimeService(string? filePath = null)
    {
        _filePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Nigat",
            "screentime.json");
        LoadOrResetForToday();
    }

    public void SampleForegroundWindow(int elapsedSeconds = 5)
    {
        EnsureToday();
        string appName = ReadActiveProcessName();
        if (string.IsNullOrWhiteSpace(appName))
        {
            return;
        }

        if (!string.Equals(appName, _lastApp, StringComparison.OrdinalIgnoreCase))
        {
            _lastApp = appName;
            _log.FocusSessions++;
        }

        _log.AppSeconds.TryGetValue(appName, out int current);
        _log.AppSeconds[appName] = current + Math.Max(1, elapsedSeconds);

        _ticksSinceSave++;
        if (_ticksSinceSave >= 6)
        {
            _ticksSinceSave = 0;
            SaveAtomic();
        }

        Updated?.Invoke();
    }

    public List<AppUsageEntry> GetTopApps(int limit = 5)
    {
        EnsureToday();
        return _log.AppSeconds
            .OrderByDescending(kv => kv.Value)
            .Take(limit)
            .Select(kv => new AppUsageEntry(kv.Key, kv.Value))
            .ToList();
    }

    public static string FormatDuration(int totalSeconds)
    {
        int mins = totalSeconds / 60;
        int hrs = mins / 60;
        int remMins = mins % 60;
        if (hrs > 0)
        {
            return $"{hrs}h {remMins}m";
        }
        return mins > 0 ? $"{mins}m" : $"{totalSeconds}s";
    }

    private void EnsureToday()
    {
        string today = DateTime.Now.ToString("yyyy-MM-dd");
        if (!string.Equals(_log.DateKey, today, StringComparison.Ordinal))
        {
            _log = new DailyLog { DateKey = today };
            _lastApp = string.Empty;
        }
    }

    private void LoadOrResetForToday()
    {
        string today = DateTime.Now.ToString("yyyy-MM-dd");
        try
        {
            if (File.Exists(_filePath))
            {
                string json = File.ReadAllText(_filePath, Encoding.UTF8);
                DailyLog? loaded = JsonSerializer.Deserialize<DailyLog>(json, _jsonOptions);
                if (loaded is not null && string.Equals(loaded.DateKey, today, StringComparison.Ordinal))
                {
                    _log = loaded;
                    return;
                }
            }
        }
        catch
        {
        }

        _log = new DailyLog { DateKey = today };
    }

    public void SaveAtomic()
    {
        try
        {
            string? dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string tmp = _filePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(_log, _jsonOptions), new UTF8Encoding(false));
            File.Move(tmp, _filePath, overwrite: true);
        }
        catch
        {
        }
    }

    private static string ReadActiveProcessName()
    {
        if (!OperatingSystem.IsWindows())
        {
            return string.Empty;
        }

        try
        {
            IntPtr hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero)
            {
                return string.Empty;
            }

            _ = GetWindowThreadProcessId(hwnd, out uint pid);
            if (pid == 0)
            {
                return string.Empty;
            }

            using var proc = Process.GetProcessById((int)pid);
            string raw = proc.ProcessName;
            if (string.IsNullOrWhiteSpace(raw) || string.Equals(raw, "Nigat", StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            return raw switch
            {
                "chrome" => "Google Chrome",
                "msedge" => "Microsoft Edge",
                "Code" => "VS Code",
                "WindowsTerminal" => "Windows Terminal",
                "explorer" => "File Explorer",
                "devenv" => "Visual Studio",
                _ => char.ToUpperInvariant(raw[0]) + raw[1..]
            };
        }
        catch
        {
            return string.Empty;
        }
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
}
