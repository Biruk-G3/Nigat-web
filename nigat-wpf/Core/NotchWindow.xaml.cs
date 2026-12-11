using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using Nigat.Localization;
using Nigat.Panels;
using Nigat.Services;
using Nigat.Settings;

namespace Nigat.Core;

/// <summary>
/// Main notch overlay window.
/// Phase 6 adds SettingsService-driven dock order/visibility, configurable hover collapse delay,
/// target monitor selection, Win32 RegisterHotKey toggle, and tray pause/resume support.
/// </summary>
public partial class NotchWindow : Window
{
    private const int PollIntervalMs = 30;
    private const int FullscreenCheckEveryTicks = 5;   // ~150 ms
    private const int EqualizerStepEveryTicks = 5;     // ~150 ms while music plays
    private const int ClockRefreshEveryTicks = 33;     // ~1.0 s
    private const int TopmostAssertEveryTicks = 66;    // ~2.0 s
    private const int PowerRefreshEveryTicks = 166;    // ~5.0 s
    private const int LicenseCheckEveryTicks = 1800;   // ~60.0 s
    private const int CloudSyncEveryTicks = 30000;     // ~15.0 min

    private readonly SettingsService _settingsService;
    private readonly ITrialService _trialService;
    private readonly ILicenseService _licenseService;
    private readonly CloudSyncService _cloudSyncService;
    private readonly NotchSpringController _spring = new();
    private readonly HoverTracker _hoverTracker = new();
    private readonly GlobalHotkeyService _hotkeyService = new();
    private readonly EthiopianCalendarService _calendarService = new();
    private readonly TimerService _timerService = new();
    private readonly NotesService _notesService = new();
    private readonly MediaService _mediaService = new();
    private readonly SystemVolumeService _volumeService = new();
    private readonly PowerService _powerService = new();
    private readonly SystemStatsService _statsService = new();
    private readonly AmbientSoundService _soundService = new();
    private readonly QuickControlsService _controlsService = new();
    private readonly ScreenTimeService _screenTimeService = new();
    private readonly WeatherService _weatherService = new();
    private readonly ClipboardService _clipboardService = new();
    private readonly ShelfService _shelfService = new();
    private readonly WorkspaceDataService _workspaceData = new();
    private readonly PortWatcherService _portWatcherService = new();
    private readonly MacroService _macroService = new();
    private readonly PhoneRemoteServer _phoneRemoteServer;
    private readonly DispatcherTimer _pollTimer;

    private readonly Dictionary<string, IPanel> _allPanels = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<IPanel> _panels = [];
    private readonly Dictionary<string, Button> _dockButtons = new(StringComparer.OrdinalIgnoreCase);

    private HomePanel? _homePanel;
    private TimersPanel? _timersPanel;
    private NotesPanel? _notesPanel;
    private MusicPanel? _musicPanel;
    private PowerPanel? _powerPanel;
    private StatsPanel? _statsPanel;
    private SoundsPanel? _soundsPanel;
    private VolumePanel? _volumePanel;
    private CalendarPanel? _calendarPanel;
    private ClipboardPanel? _clipboardPanel;
    private DownloadsPanel? _downloadsPanel;
    private QuickControlsPanel? _controlsPanel;
    private ShelfPanel? _shelfPanel;
    private ConverterPanel? _converterPanel;
    private ScreenTimePanel? _screenTimePanel;
    private WeatherPanel? _weatherPanel;
    private LinksPanel? _linksPanel;
    private EmojiPanel? _emojiPanel;
    private ColorPanel? _colorPanel;
    private MessagePanel? _messagePanel;
    private SnippetsPanel? _snippetsPanel;
    private ScratchpadPanel? _scratchpadPanel;
    private RemotePanel? _remotePanel;
    private PortsPanel? _portsPanel;
    private DevToolsPanel? _devToolsPanel;
    private MacrosPanel? _macrosPanel;
    private LicensePanel? _licensePanel;
    private IPanel? _activePanel;

    private HwndSource? _hwndSource;
    private IntPtr _hwnd;
    private bool _isRenderLoopAttached;
    private long _lastFrameTimestamp;
    private int _pollTickCount;
    private int _equalizerFrame;
    private bool _isHiddenForFullscreen;
    private bool _isPaused;
    private bool _isPrivacyShieldActive;
    private bool _isUpdatingSettingsFromPanel;
    private bool _lastClickThroughState = true;
    private bool _allowActivationForTextInput;
    private DateTime? _alertSwellUntilUtc;
    private string _alertBannerText = string.Empty;
    private string _alertDotBrushKey = "NigatAccentGoldBrush";
    private LicenseState _licenseState = LicenseState.Trial;
    private TrialStatus _latestTrialStatus = new(false, false, 0, TrialService.TrialDurationDays, false, DateTime.UtcNow);

    public bool IsRenderLoopActive => _isRenderLoopAttached;
    public bool IsPaused => _isPaused;
    public bool IsHotkeyRegistered => _hotkeyService.IsRegistered;
    public NotesService NotesService => _notesService;
    public LicenseState CurrentLicenseState => _licenseState;
    public TrialStatus CurrentTrialStatus => _latestTrialStatus;

    public event Action<bool>? PausedChanged;
    public event Action? LicenseStateChanged;
    public event Action? SettingsRequested;

    public NotchWindow()
        : this(
            new SettingsService(),
            new TrialService(new DpapiFileTrialStore(), new RegistryTrialStore()),
            new LicenseService(new DpapiLicenseStore(), null, DpapiLicenseStore.ReadWindowsMachineIdentifier()))
    {
    }

    public NotchWindow(
        SettingsService settingsService,
        ITrialService trialService,
        ILicenseService licenseService)
    {
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
        _trialService = trialService ?? throw new ArgumentNullException(nameof(trialService));
        _licenseService = licenseService ?? throw new ArgumentNullException(nameof(licenseService));
        _cloudSyncService = new CloudSyncService(_licenseService);
        _phoneRemoteServer = new PhoneRemoteServer(BuildRemoteSnapshot, DispatchRemoteAction);
        InitializeComponent();

        _workspaceData.Changed += OnWorkspaceDataChanged;

        InitializePanels();
        _timerService.StateChanged += OnTimerStateChanged;
        _timerService.Completed += OnTimerCompleted;
        _mediaService.SnapshotChanged += OnMediaSnapshotChanged;
        _powerService.SnapshotChanged += OnPowerSnapshotChanged;
        _powerService.AlertTriggered += OnPowerAlertTriggered;
        _settingsService.SettingsChanged += OnExternalSettingsChanged;

        _pollTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(PollIntervalMs)
        };
        _pollTimer.Tick += OnPollTick;

        ApplySettings(_settingsService.Current, repositionWindow: false, reregisterHotkey: false);
        EvaluateTrialAndLicenseState(allowReminderAlert: false);
    }

    private void InitializePanels()
    {
        _homePanel = new HomePanel(
            _calendarService,
            _timerService,
            _mediaService,
            NavigateToPanel,
            OnHomeClockOrLanguageChanged);
        _timersPanel = new TimersPanel(_timerService);
        _notesPanel = new NotesPanel(_notesService, _workspaceData);
        _musicPanel = new MusicPanel(_mediaService, _volumeService);
        _powerPanel = new PowerPanel(_powerService, OnPowerThresholdsEdited);
        _statsPanel = new StatsPanel(_statsService, _powerService);
        _soundsPanel = new SoundsPanel(_soundService);
        _volumePanel = new VolumePanel(_volumeService);
        _calendarPanel = new CalendarPanel(_calendarService, _workspaceData);
        _clipboardPanel = new ClipboardPanel(_clipboardService);
        _downloadsPanel = new DownloadsPanel();
        _controlsPanel = new QuickControlsPanel(_controlsService);
        _shelfPanel = new ShelfPanel(_shelfService);
        _converterPanel = new ConverterPanel();
        _screenTimePanel = new ScreenTimePanel(_screenTimeService);
        _weatherPanel = new WeatherPanel(_weatherService);
        _linksPanel = new LinksPanel(_workspaceData);
        _emojiPanel = new EmojiPanel();
        _colorPanel = new ColorPanel();
        _messagePanel = new MessagePanel(_workspaceData);
        _snippetsPanel = new SnippetsPanel(_workspaceData);
        _scratchpadPanel = new ScratchpadPanel(_workspaceData);
        _remotePanel = new RemotePanel(_phoneRemoteServer);
        _portsPanel = new PortsPanel(_portWatcherService);
        _devToolsPanel = new DevToolsPanel();
        _macrosPanel = new MacrosPanel(_macroService);
        _licensePanel = new LicensePanel(_licenseService, _notesService, OnLicenseActivatedFromPanel, _cloudSyncService);

        IPanel[] panels =
        [
            _homePanel,
            _musicPanel,
            _volumePanel,
            _calendarPanel,
            _clipboardPanel,
            _downloadsPanel,
            _controlsPanel,
            _shelfPanel,
            _converterPanel,
            _timersPanel,
            _statsPanel,
            _screenTimePanel,
            _weatherPanel,
            _linksPanel,
            _emojiPanel,
            _colorPanel,
            _messagePanel,
            _soundsPanel,
            _snippetsPanel,
            _scratchpadPanel,
            _notesPanel,
            _powerPanel,
            _remotePanel,
            _portsPanel,
            _devToolsPanel,
            _macrosPanel,
            _licensePanel
        ];

        foreach (IPanel p in panels)
        {
            _allPanels[p.Id] = p;
        }

        RebuildPanelsFromSettings(_settingsService.Current);
    }

    private void RebuildPanelsFromSettings(NigatSettings settings)
    {
        var enabled = new HashSet<string>(settings.EnabledPanels, StringComparer.OrdinalIgnoreCase);
        _panels.Clear();

        foreach (string id in settings.PanelOrder)
        {
            if (enabled.Contains(id) && _allPanels.TryGetValue(id, out IPanel? panel))
            {
                _panels.Add(panel);
            }
        }

        if (_panels.Count == 0 && _homePanel is not null)
        {
            _panels.Add(_homePanel);
        }

        BuildDock();
        _homePanel?.UpdateLauncherPanels(settings.PanelOrder, settings.EnabledPanels);
        DockBorder.Visibility = Visibility.Visible;

        if (_activePanel is null || !_panels.Contains(_activePanel))
        {
            SelectPanel(_panels[0], animateResize: _hoverTracker.IsExpanded);
        }
        else
        {
            UpdateDockHighlight();
            UpdateFreemiumOverlay();
        }
    }

    private void BuildDock()
    {
        DockPanelHost.Children.Clear();
        _dockButtons.Clear();

        foreach (IPanel panel in _panels)
        {
            var iconPath = new Path
            {
                Data = panel.IconGeometry,
                Width = 14,
                Height = 14,
                Stretch = Stretch.Uniform,
                StrokeThickness = 1.6,
                Stroke = (Brush)Application.Current.FindResource("NigatTextMutedBrush"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            var button = new Button
            {
                Content = iconPath,
                Style = (Style)Application.Current.FindResource("NigatDockIconButtonStyle"),
                Margin = new Thickness(2, 0, 2, 0),
                Tag = panel,
                ToolTip = LocalizationService.Instance.GetString(panel.TitleKey)
            };

            button.Click += (_, _) => SelectPanel(panel, animateResize: _hoverTracker.IsExpanded);
            DockPanelHost.Children.Add(button);
            _dockButtons[panel.Id] = button;
        }

        UpdateDockHighlight();
    }

    private void NavigateToPanel(string panelId)
    {
        foreach (IPanel panel in _panels)
        {
            if (string.Equals(panel.Id, panelId, StringComparison.OrdinalIgnoreCase))
            {
                SelectPanel(panel, animateResize: _hoverTracker.IsExpanded);
                return;
            }
        }

        if (_allPanels.TryGetValue(panelId, out IPanel? fallbackPanel))
        {
            SelectPanel(fallbackPanel, animateResize: _hoverTracker.IsExpanded);
        }
    }

    private void SelectPanel(IPanel panel, bool animateResize)
    {
        if (ReferenceEquals(_activePanel, panel))
        {
            panel.OnActivated();
            return;
        }

        _activePanel?.OnDeactivated();
        _activePanel = panel;
        PanelHost.Content = panel.View;
        panel.OnActivated();

        // Update Top Header Bar with active panel info
        HeaderPanelTitle.Text = LocalizationService.Instance.GetString(panel.TitleKey);
        HeaderPanelIcon.Data = panel.IconGeometry;

        // Leaving a TextBox panel restores zero-focus-steal mode immediately.
        if (Keyboard.FocusedElement is TextBoxBase)
        {
            Keyboard.ClearFocus();
            RestoreNoActivateMode();
        }

        UpdateDockHighlight();
        UpdateFreemiumOverlay();

        if (animateResize && _hoverTracker.IsExpanded)
        {
            _spring.Expand(panel.ExpandedWidth, panel.ExpandedHeight);
            StartRenderLoop();
        }
    }

    private void UpdateFreemiumOverlay()
    {
        bool locked = _licenseState == LicenseState.TrialExpired &&
                      _activePanel is not null &&
                      !LicenseService.IsFreePanel(_activePanel.Id);
        FreemiumLockOverlay.Visibility = locked ? Visibility.Visible : Visibility.Collapsed;
        PanelHost.Visibility = locked ? Visibility.Collapsed : Visibility.Visible;
        if (locked)
        {
            FreemiumDeviceIdText.Text = $"Device ID: {_licenseService.DeviceId}";
        }
    }

    private void UpdateDockHighlight()
    {
        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        Brush muted = (Brush)Application.Current.FindResource("NigatTextMutedBrush");
        Brush darkText = (Brush)Application.Current.FindResource("NigatPillBackgroundBrush");

        foreach (IPanel panel in _panels)
        {
            if (!_dockButtons.TryGetValue(panel.Id, out Button? button))
            {
                continue;
            }

            bool isActive = ReferenceEquals(panel, _activePanel);
            bool isGated = _licenseState == LicenseState.TrialExpired && !LicenseService.IsFreePanel(panel.Id);
            button.ToolTip = LocalizationService.Instance.GetString(panel.TitleKey);
            button.Opacity = isGated ? 0.45 : 1.0;

            if (button.Content is Path path)
            {
                if (isActive)
                {
                    button.Background = gold;
                    button.BorderBrush = gold;
                    path.Stroke = darkText;
                }
                else
                {
                    button.Background = Brushes.Transparent;
                    button.BorderBrush = Brushes.Transparent;
                    path.Stroke = muted;
                }
            }
        }
    }

    private void OnHomeClockOrLanguageChanged()
    {
        _isUpdatingSettingsFromPanel = true;
        try
        {
            string currentLang = LocalizationService.Instance.CurrentLanguageCode;
            EthiopianTimeMode currentMode = _homePanel?.TimeMode ?? EthiopianTimeMode.EthiopianTime;
            _settingsService.Update(s =>
            {
                s.Language = currentLang;
                s.TimeMode = currentMode;
            });
        }
        finally
        {
            _isUpdatingSettingsFromPanel = false;
        }

        RefreshLocalizedUi();
    }

    private void OnPowerThresholdsEdited()
    {
        _isUpdatingSettingsFromPanel = true;
        try
        {
            _settingsService.Update(s =>
            {
                s.PowerCutAlertEnabled = _powerService.PowerCutAlertEnabled;
                s.LowBatteryPercent = _powerService.LowThresholdPercent;
                s.CriticalBatteryPercent = _powerService.CriticalThresholdPercent;
            });
        }
        finally
        {
            _isUpdatingSettingsFromPanel = false;
        }
    }

    private void OnExternalSettingsChanged(NigatSettings updated)
    {
        if (_isUpdatingSettingsFromPanel)
        {
            return;
        }

        Dispatcher.BeginInvoke(() => ApplySettings(updated, repositionWindow: true, reregisterHotkey: true));
    }

    public void ApplySettings(NigatSettings settings, bool repositionWindow = true, bool reregisterHotkey = true)
    {
        ThemeService.ApplyTheme(settings.ThemeId);
        LocalizationService.Instance.SetLanguage(settings.Language);
        _hoverTracker.CollapseDelayMs = settings.HoverCollapseDelayMs;

        _homePanel?.ApplySettings(
            settings.ShowEthiopianDatePrimary,
            settings.TimeMode,
            settings.PanelOrder,
            settings.EnabledPanels);

        _powerService.PowerCutAlertEnabled = settings.PowerCutAlertEnabled;
        _powerService.LowThresholdPercent = settings.LowBatteryPercent;
        _powerService.CriticalThresholdPercent = settings.CriticalBatteryPercent;
        _powerPanel?.RefreshDisplay();

        RebuildPanelsFromSettings(settings);
        BuildThemeBar();
        RefreshLocalizedUi();

        if (repositionWindow && _hwnd != IntPtr.Zero && !_isHiddenForFullscreen && !_isPaused)
        {
            if (Visibility != Visibility.Visible)
            {
                Visibility = Visibility.Visible;
            }
            DisplayPositioner.PositionAtTopCenter(this, settings.MonitorDeviceName);
            Win32Interop.AssertTopmost(_hwnd);
        }

        if (reregisterHotkey && _hwnd != IntPtr.Zero)
        {
            _hotkeyService.Register(_hwnd, settings.GlobalHotkey, out _);
        }
    }

    private void RefreshLocalizedUi()
    {
        foreach (IPanel panel in _allPanels.Values)
        {
            panel.RefreshLocalization();
        }
        _licensePanel?.RefreshLocalization();
        if (_activePanel is not null)
        {
            HeaderPanelTitle.Text = LocalizationService.Instance.GetString(_activePanel.TitleKey);
            HeaderPanelIcon.Data = _activePanel.IconGeometry;
        }
        UpdateDockHighlight();
        BuildThemeBar();
        RefreshCollapsedPillText();
        RefreshHeaderStatus();
    }

    private void BuildThemeBar()
    {
        if (ThemeBarHost is null)
        {
            return;
        }

        ThemeBarHost.Children.Clear();
        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        Brush primary = (Brush)Application.Current.FindResource("NigatTextPrimaryBrush");
        Brush subtle = (Brush)Application.Current.FindResource("NigatPillInnerHighlightBrush");
        string activeId = _settingsService.Current.ThemeId;

        foreach (NigatThemeDefinition theme in ThemeService.Themes)
        {
            bool isSelected = string.Equals(theme.Id, activeId, StringComparison.OrdinalIgnoreCase);
            var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            row.Children.Add(new Ellipse
            {
                Width = 8,
                Height = 8,
                Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(theme.AccentHex)),
                Margin = new Thickness(0, 0, 5, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            row.Children.Add(new TextBlock
            {
                Text = theme.Name,
                FontSize = 10,
                Foreground = isSelected ? gold : primary,
                FontWeight = isSelected ? FontWeights.SemiBold : FontWeights.Normal,
                VerticalAlignment = VerticalAlignment.Center
            });

            var btn = new Button
            {
                Style = (Style)Application.Current.FindResource("NigatNotchButtonStyle"),
                Padding = new Thickness(7, 2.5, 7, 2.5),
                Margin = new Thickness(0, 0, 5, 0),
                BorderBrush = isSelected ? gold : subtle,
                Content = row
            };

            string targetThemeId = theme.Id;
            btn.Click += (_, _) => SelectTheme(targetThemeId);
            ThemeBarHost.Children.Add(btn);
        }

        HeaderThemeButton.ToolTip = $"Theme: {ThemeService.Current.Name}";
    }

    private void SelectTheme(string themeId)
    {
        _isUpdatingSettingsFromPanel = true;
        try
        {
            _settingsService.Update(s => s.ThemeId = themeId);
        }
        finally
        {
            _isUpdatingSettingsFromPanel = false;
        }

        ThemeService.ApplyTheme(themeId);
        BuildThemeBar();
        UpdateDockHighlight();
        _activePanel?.OnActivated();
        RefreshCollapsedPillText();
        ThemeBar.Visibility = Visibility.Collapsed;
    }

    private void OnHeaderThemeClicked(object sender, RoutedEventArgs e)
    {
        BuildThemeBar();
        ThemeBar.Visibility = ThemeBar.Visibility == Visibility.Visible
            ? Visibility.Collapsed
            : Visibility.Visible;
    }

    private void OnHeaderBrandClicked(object sender, MouseButtonEventArgs e)
    {
        if (_homePanel is not null)
        {
            SelectPanel(_homePanel, animateResize: _hoverTracker.IsExpanded);
        }
    }

    private void OnHeaderSettingsClicked(object sender, RoutedEventArgs e)
    {
        SettingsRequested?.Invoke();
    }

    private void OnHeaderShieldClicked(object sender, RoutedEventArgs e)
    {
        TogglePrivacyShield();
    }

    private void OnGoToLicenseClicked(object sender, RoutedEventArgs e)
    {
        if (_licensePanel is not null)
        {
            SelectPanel(_licensePanel, animateResize: _hoverTracker.IsExpanded);
        }
    }

    public void TogglePrivacyShield()
    {
        _isPrivacyShieldActive = !_isPrivacyShieldActive;
        _notesPanel?.SetPrivacyShield(_isPrivacyShieldActive);
        _clipboardPanel?.SetPrivacyShield(_isPrivacyShieldActive);
        _messagePanel?.SetPrivacyShield(_isPrivacyShieldActive);

        HeaderShieldIcon.Stroke = (Brush)Application.Current.FindResource(
            _isPrivacyShieldActive ? "NigatStatusAlertBrush" : "NigatTextMutedBrush");
        HeaderShieldButton.ToolTip = _isPrivacyShieldActive
            ? "Privacy Shield ACTIVE (Click to reveal Notes/Clipboard)"
            : "Toggle Screen-Share Privacy Shield";
        RefreshCollapsedPillText();
    }

    private void RefreshHeaderStatus()
    {
        int pct = Math.Clamp(_powerService.Current.BatteryPercent, 0, 100);
        HeaderBatteryText.Text = $"{pct}%";
        HeaderBatteryBolt.Visibility = _powerService.Current.IsCharging ? Visibility.Visible : Visibility.Collapsed;

        bool isAmharic = LocalizationService.Instance.IsAmharic;
        EthiopianTimeMode timeMode = _homePanel?.TimeMode ?? _settingsService.Current.TimeMode;
        HeaderClockText.Text = EthiopianCalendarService.FormatTime(DateTime.Now, timeMode, isAmharic);
    }

    public void RefreshTrialAndLicenseState()
    {
        EvaluateTrialAndLicenseState(allowReminderAlert: false);
    }

    private void OnLicenseActivatedFromPanel()
    {
        StoredLicenseRecord? lic = _licenseService.CurrentLicense;
        if (lic is not null)
        {
            _isUpdatingSettingsFromPanel = true;
            try
            {
                _settingsService.Update(s => s.LicenseKeyStub = lic.LicenseKey);
            }
            finally
            {
                _isUpdatingSettingsFromPanel = false;
            }
        }

        EvaluateTrialAndLicenseState(allowReminderAlert: false);
    }

    private void EvaluateTrialAndLicenseState(bool allowReminderAlert)
    {
        _licenseState = _licenseService.EvaluateOverallState(_trialService, DateTime.UtcNow, out _latestTrialStatus);
        _homePanel?.ApplyLicenseState(_licenseState, _latestTrialStatus);
        _licensePanel?.UpdateTrialStatus(_latestTrialStatus, _licenseState);

        DockBorder.Visibility = Visibility.Visible;
        if (_licenseState == LicenseState.TrialExpired && _phoneRemoteServer.IsRunning)
        {
            _phoneRemoteServer.Stop();
        }

        UpdateDockHighlight();
        UpdateFreemiumOverlay();

        if (allowReminderAlert &&
            _hwnd != IntPtr.Zero &&
            _licenseState == LicenseState.Trial &&
            _latestTrialStatus.ShouldShowGentleReminder)
        {
            string todayUtc = DateTime.UtcNow.ToString("yyyy-MM-dd");
            if (!string.Equals(_settingsService.Current.LastTrialReminderDate, todayUtc, StringComparison.Ordinal))
            {
                _isUpdatingSettingsFromPanel = true;
                try
                {
                    _settingsService.Update(s => s.LastTrialReminderDate = todayUtc);
                }
                finally
                {
                    _isUpdatingSettingsFromPanel = false;
                }

                string reminderText = LocalizationService.Instance.Format(
                    "TrialReminderBanner",
                    Math.Max(1, _latestTrialStatus.DaysRemaining));
                TriggerPillSwellAlert(reminderText, "NigatAccentGoldBrush", width: 250.0, durationSeconds: 4);
            }
        }

        RefreshCollapsedPillText();
        LicenseStateChanged?.Invoke();
    }

    private async Task SyncCloudSubscriptionAsync()
    {
        bool ok = await _cloudSyncService.SyncAsync(_latestTrialStatus).ConfigureAwait(false);
        if (ok)
        {
            _ = Dispatcher.BeginInvoke(() => EvaluateTrialAndLicenseState(allowReminderAlert: false));
        }
    }

    private RemoteStateSnapshot BuildRemoteSnapshot()
    {
        MediaSnapshot m = _mediaService.Current;
        VolumeSnapshot vol = _volumeService.Refresh();
        string tierLabel = _licenseState switch
        {
            LicenseState.Licensed => "Pro",
            LicenseState.Grace => "Grace",
            LicenseState.Trial => $"Trial · {_latestTrialStatus.DaysRemaining}d",
            _ => "Free"
        };

        return new RemoteStateSnapshot(
            m.Title,
            m.Artist,
            m.IsPlaying,
            vol.VolumePercent,
            vol.IsMuted,
            _timerService.FormatPillDisplay(),
            _timerService.IsAnyRunning,
            _isPrivacyShieldActive,
            tierLabel,
            _macroService.ToRemoteInfos());
    }

    private RemoteStateSnapshot DispatchRemoteAction(RemoteActionRequest req)
    {
        if (!LicenseService.HasProAccess(_licenseState))
        {
            return BuildRemoteSnapshot();
        }

        Dispatcher.Invoke(() =>
        {
            switch (req.Action.ToLowerInvariant())
            {
                case "media_play_pause":
                    _ = _mediaService.TogglePlayPauseAsync();
                    break;
                case "media_next":
                    _ = _mediaService.NextTrackAsync();
                    break;
                case "media_prev":
                    _ = _mediaService.PreviousTrackAsync();
                    break;
                case "volume_set":
                    if (req.IntValue.HasValue) _volumeService.SetMasterVolume(req.IntValue.Value);
                    break;
                case "volume_mute":
                    _volumeService.ToggleMute();
                    break;
                case "timer_start":
                    _timerService.Start();
                    break;
                case "timer_pause":
                    _timerService.Pause();
                    break;
                case "timer_reset":
                    _timerService.ResetCurrent();
                    break;
                case "privacy_toggle":
                    TogglePrivacyShield();
                    break;
                case "note_append":
                    if (!string.IsNullOrWhiteSpace(req.Value))
                    {
                        _workspaceData.CreateNote("From Phone", req.Value.Trim());
                        _notesPanel?.OnActivated();
                    }
                    break;
                case "clipboard_send":
                    if (!string.IsNullOrWhiteSpace(req.Value))
                    {
                        try
                        {
                            Clipboard.SetText(req.Value.Trim());
                        }
                        catch
                        {
                        }
                    }
                    break;
                case "macro_run":
                    _macroService.ExecuteById(req.Value);
                    break;
            }
        });

        return BuildRemoteSnapshot();
    }

    private async Task RefreshRevocationAndReevaluateAsync(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return;
        }

        bool updated = await _licenseService.RefreshRevocationListAsync(url).ConfigureAwait(false);
        if (updated)
        {
            _ = Dispatcher.BeginInvoke(() => EvaluateTrialAndLicenseState(allowReminderAlert: false));
        }
    }

    public void ToggleByHotkey()
    {
        if (_hwnd == IntPtr.Zero || _isHiddenForFullscreen)
        {
            return;
        }

        if (_isPaused)
        {
            SetPaused(false);
        }

        if (_hoverTracker.TogglePinnedOpen())
        {
            if (_hoverTracker.IsExpanded)
            {
                _activePanel?.OnActivated();
                double targetW = _activePanel?.ExpandedWidth ?? NotchSpringController.ExpandedWidth;
                double targetH = _activePanel?.ExpandedHeight ?? NotchSpringController.ExpandedHeight;
                _spring.Expand(targetW, targetH);
            }
            else
            {
                _activePanel?.OnDeactivated();
                RestoreNoActivateMode();
                _spring.Collapse();
                Win32Interop.SetClickThrough(_hwnd, true);
                _lastClickThroughState = true;
            }

            StartRenderLoop();
        }
    }

    public void SetPaused(bool paused)
    {
        if (_isPaused == paused)
        {
            return;
        }

        _isPaused = paused;

        if (_isPaused)
        {
            _hoverTracker.ForceCollapse();
            RestoreNoActivateMode();
            _spring.SnapCollapsed();
            ApplySpringStateToVisuals();
            StopRenderLoop();

            if (_hwnd != IntPtr.Zero)
            {
                Win32Interop.SetClickThrough(_hwnd, true);
                _lastClickThroughState = true;
            }

            Visibility = Visibility.Hidden;
        }
        else
        {
            if (!_isHiddenForFullscreen)
            {
                Visibility = Visibility.Visible;
                if (_hwnd != IntPtr.Zero)
                {
                    DisplayPositioner.PositionAtTopCenter(this, _settingsService.Current.MonitorDeviceName);
                    Win32Interop.AssertTopmost(_hwnd);
                }
            }
        }

        PausedChanged?.Invoke(_isPaused);
    }

    private void OnWorkspaceDataChanged()
    {
        Dispatcher.BeginInvoke(RefreshCollapsedPillText);
    }

    private void OnTimerStateChanged()
    {
        Dispatcher.BeginInvoke(() =>
        {
            _timersPanel?.RefreshDisplay();
            _homePanel?.RefreshDisplay();
            RefreshCollapsedPillText();
        });
    }

    private void OnTimerCompleted(TimerCompletedEventArgs args)
    {
        Dispatcher.BeginInvoke(() =>
        {
            string doneLabel = LocalizationService.Instance.GetString("TimerDoneLabel");
            string text = string.IsNullOrWhiteSpace(args.TaskName)
                ? doneLabel
                : $"{doneLabel} · {args.TaskName}";
            TriggerPillSwellAlert(text, "NigatAccentGoldBrush", width: 250.0, durationSeconds: 4);
        });
    }

    private void OnMediaSnapshotChanged(MediaSnapshot snapshot)
    {
        Dispatcher.BeginInvoke(() =>
        {
            _musicPanel?.RefreshDisplay();
            _homePanel?.RefreshDisplay();
            RefreshCollapsedPillText();
        });
    }

    private void OnPowerSnapshotChanged(PowerSnapshot snapshot)
    {
        Dispatcher.BeginInvoke(() =>
        {
            _powerPanel?.RefreshDisplay();
            RefreshHeaderStatus();
        });
    }

    private void OnPowerAlertTriggered(PowerAlertEventArgs args)
    {
        Dispatcher.BeginInvoke(() =>
        {
            var loc = LocalizationService.Instance;
            (string text, string brushKey) = args.Kind switch
            {
                PowerAlertKind.PowerCut => (loc.Format("PowerCutAlertMessage", args.BatteryPercent), "NigatAccentGoldBrush"),
                PowerAlertKind.CriticalBatteryAlert => (loc.Format("CriticalBatteryMessage", args.BatteryPercent), "NigatStatusAlertBrush"),
                _ => (loc.Format("LowBatteryMessage", args.BatteryPercent), "NigatAccentGoldBrush")
            };

            TriggerPillSwellAlert(text, brushKey, width: 280.0, durationSeconds: 5);
        });
    }

    private void TriggerPillSwellAlert(string bannerText, string dotBrushKey, double width, int durationSeconds)
    {
        if (_isPaused)
        {
            return;
        }

        _alertBannerText = bannerText;
        _alertDotBrushKey = dotBrushKey;
        _alertSwellUntilUtc = DateTime.UtcNow.AddSeconds(durationSeconds);

        RefreshCollapsedPillText();

        if (!_hoverTracker.IsExpanded && !_isHiddenForFullscreen)
        {
            _spring.Width.SetTarget(width);
            _spring.Height.SetTarget(36.0);
            _spring.CornerRadius.SetTarget(18.0);
            StartRenderLoop();
        }
    }

    private void RefreshCollapsedPillText()
    {
        bool isAmharic = LocalizationService.Instance.IsAmharic;
        EthiopianTimeMode timeMode = _homePanel?.TimeMode ?? _settingsService.Current.TimeMode;

        if (_alertSwellUntilUtc.HasValue && DateTime.UtcNow < _alertSwellUntilUtc.Value)
        {
            CollapsedEqualizer.Visibility = Visibility.Collapsed;
            CollapsedStatusDot.Fill = (Brush)Application.Current.FindResource(_alertDotBrushKey);
            CollapsedStatusDot.Visibility = Visibility.Visible;
            CollapsedPillText.Text = _alertBannerText;
            return;
        }

        if (_isPrivacyShieldActive)
        {
            CollapsedEqualizer.Visibility = Visibility.Collapsed;
            CollapsedStatusDot.Fill = (Brush)Application.Current.FindResource("NigatStatusAlertBrush");
            CollapsedStatusDot.Visibility = Visibility.Visible;
            CollapsedPillText.Text = "🛡 Shield Active";
            return;
        }

        if (_licenseState == LicenseState.TrialExpired)
        {
            CollapsedEqualizer.Visibility = Visibility.Collapsed;
            CollapsedStatusDot.Fill = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
            CollapsedStatusDot.Visibility = Visibility.Visible;
            CollapsedPillText.Text = EthiopianCalendarService.FormatTime(DateTime.Now, timeMode, isAmharic);
            return;
        }

        bool isMusicPlaying = _mediaService.Current.IsPlaying;
        CollapsedEqualizer.Visibility = isMusicPlaying ? Visibility.Visible : Visibility.Collapsed;

        if (_timerService.HasActivePillReadout)
        {
            CollapsedStatusDot.Fill = (Brush)Application.Current.FindResource("NigatStatusSuccessBrush");
            CollapsedStatusDot.Visibility = (!isMusicPlaying && _timerService.IsAnyRunning)
                ? Visibility.Visible
                : Visibility.Collapsed;
            CollapsedPillText.Text = _timerService.FormatPillDisplay();
            return;
        }

        if (_workspaceData.Message.ShowOnNotch && !string.IsNullOrWhiteSpace(_workspaceData.Message.Text))
        {
            CollapsedStatusDot.Visibility = Visibility.Visible;
            try
            {
                CollapsedStatusDot.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(_workspaceData.Message.AccentHex));
            }
            catch
            {
                CollapsedStatusDot.Fill = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
            }
            CollapsedPillText.Text = _workspaceData.Message.Text.Trim();
            return;
        }

        CollapsedStatusDot.Visibility = Visibility.Collapsed;
        CollapsedPillText.Text = EthiopianCalendarService.FormatTime(DateTime.Now, timeMode, isAmharic);
    }

    private void StepEqualizerBars()
    {
        _equalizerFrame = (_equalizerFrame + 1) % 4;
        (double h1, double h2, double h3) = _equalizerFrame switch
        {
            0 => (5.0, 10.0, 6.0),
            1 => (9.0, 6.0, 11.0),
            2 => (7.0, 11.0, 5.0),
            _ => (10.0, 5.0, 8.0)
        };

        EqBar1.Height = h1;
        EqBar2.Height = h2;
        EqBar3.Height = h3;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        _hwnd = new WindowInteropHelper(this).Handle;
        _hwndSource = HwndSource.FromHwnd(_hwnd);
        _hwndSource?.AddHook(WndProcHook);

        Win32Interop.ApplyNotchWindowStyles(_hwnd, clickThrough: true);
        _lastClickThroughState = true;

        DisplayPositioner.PositionAtTopCenter(this, _settingsService.Current.MonitorDeviceName);
        Win32Interop.AssertTopmost(_hwnd);

        _hotkeyService.Register(_hwnd, _settingsService.Current.GlobalHotkey, out _);

        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;

        _powerService.RefreshFromSystem();
        _ = _mediaService.InitializeAsync();
        EvaluateTrialAndLicenseState(allowReminderAlert: true);
        RefreshHeaderStatus();
        _ = RefreshRevocationAndReevaluateAsync(_settingsService.Current.RevocationListUrl);
        _ = SyncCloudSubscriptionAsync();

        _pollTimer.Start();
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        DisplayPositioner.PositionAtTopCenter(this, _settingsService.Current.MonitorDeviceName);
    }

    protected override void OnClosed(EventArgs e)
    {
        _pollTimer.Stop();
        _pollTimer.Tick -= OnPollTick;

        StopRenderLoop();

        if (_notesPanel is not null)
        {
            // Flush unsaved notes synchronously during shutdown.
            Task.Run(() => _notesPanel.FlushSaveAsync()).GetAwaiter().GetResult();
        }

        _phoneRemoteServer.Dispose();
        _screenTimeService.SaveAtomic();
        _controlsService.Dispose();
        _workspaceData.Changed -= OnWorkspaceDataChanged;
        _hotkeyService.Dispose();
        _settingsService.SettingsChanged -= OnExternalSettingsChanged;
        _timerService.StateChanged -= OnTimerStateChanged;
        _timerService.Completed -= OnTimerCompleted;
        _mediaService.SnapshotChanged -= OnMediaSnapshotChanged;
        _powerService.SnapshotChanged -= OnPowerSnapshotChanged;
        _powerService.AlertTriggered -= OnPowerAlertTriggered;
        _soundService.Dispose();
        _mediaService.Dispose();

        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;

        _hwndSource?.RemoveHook(WndProcHook);
        _hwndSource = null;

        base.OnClosed(e);
    }

    private void OnWindowPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (FindAncestorTextBox(e.OriginalSource as DependencyObject) is TextBoxBase textBox)
        {
            // Temporarily permit activation so the user can type Amharic/English on the very first click.
            _allowActivationForTextInput = true;
            Win32Interop.SetNoActivate(_hwnd, enabled: false);
            if (!IsActive)
            {
                Activate();
            }
            textBox.Focus();
            return;
        }

        if (Keyboard.FocusedElement is TextBoxBase)
        {
            Keyboard.ClearFocus();
        }

        RestoreNoActivateMode();
    }

    private void OnWindowDeactivated(object? sender, EventArgs e)
    {
        if (Keyboard.FocusedElement is TextBoxBase)
        {
            Keyboard.ClearFocus();
        }

        RestoreNoActivateMode();
    }

    private void RestoreNoActivateMode()
    {
        _allowActivationForTextInput = false;
        Win32Interop.SetNoActivate(_hwnd, enabled: true);
    }

    private static TextBoxBase? FindAncestorTextBox(DependencyObject? element)
    {
        while (element is not null)
        {
            if (element is TextBoxBase textBox)
            {
                return textBox;
            }
            element = VisualTreeHelper.GetParent(element);
        }
        return null;
    }

    private void OnPollTick(object? sender, EventArgs e)
    {
        if (_hwnd == IntPtr.Zero)
        {
            return;
        }

        _pollTickCount++;

        // Advance running timer, ambient sound sleep timer, and keep-awake expiry deterministically.
        _timerService.Tick(DateTime.UtcNow);
        _soundService.Tick(DateTime.UtcNow);
        if (_controlsService.Tick(DateTime.UtcNow) && ReferenceEquals(_activePanel, _controlsPanel))
        {
            _controlsPanel?.RefreshDisplay();
        }

        if (_isPaused)
        {
            return;
        }

        // End completion swell alert smoothly once its window expires.
        if (_alertSwellUntilUtc.HasValue && DateTime.UtcNow >= _alertSwellUntilUtc.Value)
        {
            _alertSwellUntilUtc = null;
            RefreshCollapsedPillText();
            if (!_hoverTracker.IsExpanded)
            {
                _spring.Collapse();
                StartRenderLoop();
            }
        }

        if (_pollTickCount % EqualizerStepEveryTicks == 0 &&
            _mediaService.Current.IsPlaying &&
            !_hoverTracker.IsExpanded &&
            !_isHiddenForFullscreen &&
            !_alertSwellUntilUtc.HasValue)
        {
            StepEqualizerBars();
        }

        if (_pollTickCount % ClockRefreshEveryTicks == 0)
        {
            _clipboardService.PollClipboardSta();
            ReminderItem? due = _workspaceData.PopDueReminder(DateTime.UtcNow);
            if (due is not null)
            {
                TriggerPillSwellAlert($"🔔 {due.Title}", "NigatAccentGoldBrush", width: 270.0, durationSeconds: 6);
            }

            RefreshHeaderStatus();
            if (_hoverTracker.IsExpanded)
            {
                if (ReferenceEquals(_activePanel, _homePanel))
                {
                    _homePanel?.RefreshDisplay();
                }
                else if (ReferenceEquals(_activePanel, _musicPanel))
                {
                    _musicPanel?.RefreshVolume();
                    if (_mediaService.Current.IsPlaying)
                    {
                        _ = _mediaService.RefreshSnapshotAsync();
                    }
                }
            }
            RefreshCollapsedPillText();
        }

        if (_pollTickCount % PowerRefreshEveryTicks == 0)
        {
            _powerService.RefreshFromSystem();
            _screenTimeService.SampleForegroundWindow(5);
        }

        if (_pollTickCount % LicenseCheckEveryTicks == 0)
        {
            EvaluateTrialAndLicenseState(allowReminderAlert: true);
        }

        if (_pollTickCount % CloudSyncEveryTicks == 0)
        {
            _ = SyncCloudSubscriptionAsync();
        }

        if (_pollTickCount % FullscreenCheckEveryTicks == 0)
        {
            bool fullscreenActive = FullscreenDetector.IsTargetMonitorFullscreen(
                _hwnd,
                _settingsService.Current.MonitorDeviceName);
            if (fullscreenActive && !_isHiddenForFullscreen)
            {
                EnterFullscreenStepAside();
                return;
            }

            if (!fullscreenActive && _isHiddenForFullscreen)
            {
                ExitFullscreenStepAside();
            }
        }

        if (_isHiddenForFullscreen || Visibility != Visibility.Visible)
        {
            return;
        }

        if (_pollTickCount % TopmostAssertEveryTicks == 0)
        {
            Win32Interop.AssertTopmost(_hwnd);
        }

        if (!Win32Interop.TryGetCursorPositionPx(out Win32Interop.POINT cursorPx))
        {
            return;
        }

        if (PresentationSource.FromVisual(PillShell) is null)
        {
            return;
        }

        Point topLeftPx = PillShell.PointToScreen(new Point(0, 0));
        Point bottomRightPx = PillShell.PointToScreen(new Point(PillShell.ActualWidth, PillShell.ActualHeight));
        double dpiScale = VisualTreeHelper.GetDpi(this).DpiScaleX;

        // While actively typing in Notes or Pomodoro Task Name, keep the notch expanded.
        bool isTypingInNotch = Keyboard.FocusedElement is TextBoxBase;
        bool stateChanged = isTypingInNotch
            ? false
            : _hoverTracker.Update(
                cursorPx.X,
                cursorPx.Y,
                topLeftPx.X,
                topLeftPx.Y,
                bottomRightPx.X,
                bottomRightPx.Y,
                dpiScale,
                DateTime.UtcNow);

        bool shouldBeClickThrough = !isTypingInNotch && !_hoverTracker.IsCursorInside;
        if (shouldBeClickThrough != _lastClickThroughState)
        {
            Win32Interop.SetClickThrough(_hwnd, shouldBeClickThrough);
            _lastClickThroughState = shouldBeClickThrough;
        }

        if (stateChanged)
        {
            if (_hoverTracker.IsExpanded)
            {
                _activePanel?.OnActivated();
                double targetW = _activePanel?.ExpandedWidth ?? NotchSpringController.ExpandedWidth;
                double targetH = _activePanel?.ExpandedHeight ?? NotchSpringController.ExpandedHeight;
                _spring.Expand(targetW, targetH);
            }
            else
            {
                _activePanel?.OnDeactivated();
                RestoreNoActivateMode();
                _spring.Collapse();
            }

            StartRenderLoop();
        }
    }

    private void EnterFullscreenStepAside()
    {
        _isHiddenForFullscreen = true;
        _hoverTracker.ForceCollapse();
        RestoreNoActivateMode();
        _spring.SnapCollapsed();
        ApplySpringStateToVisuals();
        StopRenderLoop();

        Win32Interop.SetClickThrough(_hwnd, true);
        _lastClickThroughState = true;
        Visibility = Visibility.Hidden;
    }

    private void ExitFullscreenStepAside()
    {
        _isHiddenForFullscreen = false;
        if (!_isPaused)
        {
            Visibility = Visibility.Visible;
            DisplayPositioner.PositionAtTopCenter(this, _settingsService.Current.MonitorDeviceName);
            Win32Interop.AssertTopmost(_hwnd);
        }
    }

    private void StartRenderLoop()
    {
        if (_isRenderLoopAttached)
        {
            return;
        }

        _lastFrameTimestamp = Stopwatch.GetTimestamp();
        CompositionTarget.Rendering += OnCompositionRendering;
        _isRenderLoopAttached = true;
    }

    private void StopRenderLoop()
    {
        if (!_isRenderLoopAttached)
        {
            return;
        }

        CompositionTarget.Rendering -= OnCompositionRendering;
        _isRenderLoopAttached = false;
    }

    private void OnCompositionRendering(object? sender, EventArgs e)
    {
        long now = Stopwatch.GetTimestamp();
        double elapsedSeconds = (double)(now - _lastFrameTimestamp) / Stopwatch.Frequency;
        _lastFrameTimestamp = now;

        bool stillAnimating = _spring.Step(elapsedSeconds);
        ApplySpringStateToVisuals();

        if (!stillAnimating)
        {
            StopRenderLoop();
        }
    }

    private void ApplySpringStateToVisuals()
    {
        PillShell.Width = _spring.Width.Current;
        PillShell.Height = _spring.Height.Current;

        double radius = Math.Max(0.0, _spring.CornerRadius.Current);
        PillShell.CornerRadius = new CornerRadius(0, 0, radius, radius);

        double reveal = Math.Clamp(_spring.ContentReveal.Current, 0.0, 1.0);
        ExpandedContent.Opacity = reveal;
        ExpandedContent.IsHitTestVisible = reveal > 0.5;
        CollapsedHeader.Opacity = Math.Max(0.0, 1.0 - (reveal * 2.0));

        double scale = 0.96 + (0.04 * reveal);
        ContentScale.ScaleX = scale;
        ContentScale.ScaleY = scale;

        ExpandedShadow.Opacity = 0.45 * reveal;
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        Dispatcher.BeginInvoke(() =>
        {
            if (!_isPaused)
            {
                DisplayPositioner.PositionAtTopCenter(this, _settingsService.Current.MonitorDeviceName);
                if (!_isHiddenForFullscreen)
                {
                    Win32Interop.AssertTopmost(_hwnd);
                }
            }
        });
    }

    private void OnPowerModeChanged(object? sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.StatusChange)
        {
            Dispatcher.BeginInvoke(() => _powerService.RefreshFromSystem());
            return;
        }

        if (e.Mode == PowerModes.Resume)
        {
            Dispatcher.BeginInvoke(() =>
            {
                _powerService.RefreshFromSystem();
                _homePanel?.RefreshDisplay();
                EvaluateTrialAndLicenseState(allowReminderAlert: true);
                RefreshCollapsedPillText();
                if (!_isPaused)
                {
                    DisplayPositioner.PositionAtTopCenter(this, _settingsService.Current.MonitorDeviceName);
                    if (!_isHiddenForFullscreen)
                    {
                        Win32Interop.AssertTopmost(_hwnd);
                    }
                }
            });
        }
    }

    private IntPtr WndProcHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Win32Interop.WM_MOUSEACTIVATE)
        {
            if (!_allowActivationForTextInput)
            {
                handled = true;
                return new IntPtr(Win32Interop.MA_NOACTIVATE);
            }
        }
        else if (msg == Win32Interop.WM_HOTKEY && wParam.ToInt32() == GlobalHotkeyService.HotkeyId)
        {
            handled = true;
            Dispatcher.BeginInvoke(ToggleByHotkey);
            return IntPtr.Zero;
        }
        else if (msg == Win32Interop.WM_DISPLAYCHANGE)
        {
            Dispatcher.BeginInvoke(() =>
            {
                if (!_isPaused)
                {
                    DisplayPositioner.PositionAtTopCenter(this, _settingsService.Current.MonitorDeviceName);
                    if (!_isHiddenForFullscreen)
                    {
                        Win32Interop.AssertTopmost(_hwnd);
                    }
                }
            });
        }

        return IntPtr.Zero;
    }
}
