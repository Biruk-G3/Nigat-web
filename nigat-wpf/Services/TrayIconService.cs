using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;
using Nigat.Localization;

namespace Nigat.Services;

/// <summary>
/// Manages Nigat's Windows system tray NotifyIcon and localized context menu:
/// Toggle Notch, Pause/Resume, Settings, Start with Windows, and Quit.
/// </summary>
public sealed class TrayIconService : IDisposable
{
    private readonly Forms.NotifyIcon _notifyIcon;
    private readonly Forms.ContextMenuStrip _menu;
    private readonly Forms.ToolStripMenuItem _headerItem;
    private readonly Forms.ToolStripMenuItem _licenseStatusItem;
    private readonly Forms.ToolStripMenuItem _toggleItem;
    private readonly Forms.ToolStripMenuItem _pauseItem;
    private readonly Forms.ToolStripMenuItem _settingsItem;
    private readonly Forms.ToolStripMenuItem _startupItem;
    private readonly Forms.ToolStripMenuItem _quitItem;
    private readonly Icon _trayIcon;
    private readonly IntPtr _hIcon;

    private bool _isPaused;
    private bool _startupEnabled;
    private string _hotkeyHint = "Ctrl+Alt+N";
    private LicenseState _licenseState = LicenseState.Trial;
    private int _trialDaysRemaining = TrialService.TrialDurationDays;
    private string _licensedBuyer = string.Empty;
    private bool _disposed;

    public event Action? ToggleNotchRequested;
    public event Action? PauseResumeRequested;
    public event Action? SettingsRequested;
    public event Action<bool>? StartupToggleRequested;
    public event Action? QuitRequested;

    public TrayIconService()
    {
        (_trayIcon, _hIcon) = CreateDawnGoldTrayIcon();

        _headerItem = new Forms.ToolStripMenuItem("Nigat (ንጋት)")
        {
            Enabled = false
        };
        _licenseStatusItem = new Forms.ToolStripMenuItem
        {
            Enabled = false
        };
        _toggleItem = new Forms.ToolStripMenuItem();
        _toggleItem.Click += (_, _) => ToggleNotchRequested?.Invoke();

        _pauseItem = new Forms.ToolStripMenuItem();
        _pauseItem.Click += (_, _) => PauseResumeRequested?.Invoke();

        _settingsItem = new Forms.ToolStripMenuItem();
        _settingsItem.Click += (_, _) => SettingsRequested?.Invoke();

        _startupItem = new Forms.ToolStripMenuItem();
        _startupItem.Click += (_, _) => StartupToggleRequested?.Invoke(!_startupEnabled);

        _quitItem = new Forms.ToolStripMenuItem();
        _quitItem.Click += (_, _) => QuitRequested?.Invoke();

        _menu = new Forms.ContextMenuStrip();
        _menu.Items.Add(_headerItem);
        _menu.Items.Add(_licenseStatusItem);
        _menu.Items.Add(new Forms.ToolStripSeparator());
        _menu.Items.Add(_toggleItem);
        _menu.Items.Add(_pauseItem);
        _menu.Items.Add(_settingsItem);
        _menu.Items.Add(_startupItem);
        _menu.Items.Add(new Forms.ToolStripSeparator());
        _menu.Items.Add(_quitItem);

        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = _trayIcon,
            ContextMenuStrip = _menu,
            Visible = true
        };

        _notifyIcon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
            {
                ToggleNotchRequested?.Invoke();
            }
        };
        _notifyIcon.DoubleClick += (_, _) => SettingsRequested?.Invoke();

        RefreshLabels();
    }

    public void UpdateState(bool isPaused, bool startupEnabled, string hotkeyHint)
    {
        _isPaused = isPaused;
        _startupEnabled = startupEnabled;
        _hotkeyHint = string.IsNullOrWhiteSpace(hotkeyHint) ? "Ctrl+Alt+N" : hotkeyHint;
        RefreshLabels();
    }

    public void UpdateLicenseStatus(LicenseState state, int trialDaysRemaining, string? licensedBuyer)
    {
        _licenseState = state;
        _trialDaysRemaining = Math.Max(0, trialDaysRemaining);
        _licensedBuyer = licensedBuyer ?? string.Empty;
        RefreshLabels();
    }

    public void RefreshLabels()
    {
        var loc = LocalizationService.Instance;
        _headerItem.Text = $"{loc.GetString("AppName")} (ንጋት)";
        _licenseStatusItem.Text = _licenseState switch
        {
            LicenseState.Licensed => loc.Format("TrayLicensedStatus", string.IsNullOrWhiteSpace(_licensedBuyer) ? loc.GetString("LicensedBadge") : _licensedBuyer),
            LicenseState.Grace => "Pro (Offline Grace · 72h)",
            LicenseState.TrialExpired => "Free Tier (Clock & Calendar)",
            _ => loc.Format("TrayTrialStatus", _trialDaysRemaining)
        };
        _toggleItem.Text = $"{loc.GetString("TrayToggleNotch")} ({_hotkeyHint})";
        _pauseItem.Text = loc.GetString(_isPaused ? "TrayResume" : "TrayPause");
        _settingsItem.Text = loc.GetString("TraySettings");
        _startupItem.Text = loc.GetString("TrayStartWithWindows");
        _startupItem.Checked = _startupEnabled;
        _quitItem.Text = loc.GetString("TrayQuit");
        _notifyIcon.Text = loc.GetString(_isPaused ? "TrayTooltipPaused" : "TrayTooltip");
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }
        _disposed = true;

        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _menu.Dispose();
        _trayIcon.Dispose();

        if (_hIcon != IntPtr.Zero)
        {
            DestroyIcon(_hIcon);
        }
    }

    private static (Icon Icon, IntPtr Handle) CreateDawnGoldTrayIcon()
    {
        try
        {
            using System.IO.Stream? embeddedIcon = typeof(TrayIconService).Assembly
                .GetManifestResourceStream("Nigat.Assets.app.ico");
            if (embeddedIcon is not null)
            {
                return (new Icon(embeddedIcon, 16, 16), IntPtr.Zero);
            }

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string iconFile = System.IO.Path.Combine(baseDir, "Assets", "app.ico");
            if (System.IO.File.Exists(iconFile))
            {
                return (new Icon(iconFile, 16, 16), IntPtr.Zero);
            }

            string? processPath = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(processPath) && System.IO.File.Exists(processPath))
            {
                Icon? associated = Icon.ExtractAssociatedIcon(processPath);
                if (associated != null)
                {
                    return (new Icon(associated, 16, 16), IntPtr.Zero);
                }
            }
        }
        catch
        {
            // Gracefully fall back to procedural dawn icon
        }

        using var bmp = new Bitmap(16, 16);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            using var pillBrush = new SolidBrush(Color.FromArgb(20, 20, 22));
            g.FillEllipse(pillBrush, 1, 1, 14, 14);

            using var borderPen = new Pen(Color.FromArgb(72, 255, 255, 255), 1f);
            g.DrawEllipse(borderPen, 1, 1, 13, 13);

            using var goldBrush = new SolidBrush(Color.FromArgb(255, 176, 32));
            g.FillEllipse(goldBrush, 5, 5, 6, 6);

            using var rayPen = new Pen(Color.FromArgb(255, 176, 32), 1.3f);
            g.DrawLine(rayPen, 8, 2, 8, 4);
            g.DrawLine(rayPen, 3, 6, 5, 7);
            g.DrawLine(rayPen, 13, 6, 11, 7);
        }

        IntPtr hIcon = bmp.GetHicon();
        Icon icon = Icon.FromHandle(hIcon);
        return (icon, hIcon);
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr hIcon);
}
