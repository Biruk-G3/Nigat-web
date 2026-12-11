using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Nigat.Core;
using Nigat.Localization;
using Nigat.Services;

namespace Nigat.Panels;

public partial class HomePanel : UserControl, IPanel
{
    private readonly EthiopianCalendarService _calendarService;
    private readonly TimerService _timerService;
    private readonly MediaService _mediaService;
    private readonly Action<string> _navigateToPanel;
    private readonly Action _onClockFormatChanged;

    private EthiopianTimeMode _timeMode = EthiopianTimeMode.EthiopianTime;
    private bool _showEthiopianDatePrimary = true;
    private LicenseState _licenseState = LicenseState.Trial;
    private TrialStatus _trialStatus = new(false, false, 0, TrialService.TrialDurationDays, false, DateTime.UtcNow);

    private readonly List<string> _panelOrder = [.. Nigat.Settings.NigatSettings.CanonicalPanelIds];
    private readonly HashSet<string> _enabledPanels = new(Nigat.Settings.NigatSettings.CanonicalPanelIds, StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, (string LabelKey, string ColorHex, string Glyph)> TileCatalog =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["music"] = ("NavMusic", "#1DB954", "M9 18V5l12-2v13M9 18a3 3 0 1 1-6 0 3 3 0 0 1 6 0zm12-2a3 3 0 1 1-6 0 3 3 0 0 1 6 0z"),
            ["volume"] = ("NavVolume", "#3B82F6", "M11 5L6 9H2v6h4l5 4V5zM15.54 8.46a5 5 0 0 1 0 7.07"),
            ["calendar"] = ("NavCalendar", "#E5484D", "M3 6h18v14H3V6zm5-4v4m8-4v4M3 10h18"),
            ["clipboard"] = ("NavClipboard", "#6366F1", "M9 4h6v3H9V4zm-4 2h4m6 0h4v14H5V6z"),
            ["downloads"] = ("NavDownloads", "#06B6D4", "M12 3v12m0 0l-4-4m4 4l4-4M4 17v3h16v-3"),
            ["controls"] = ("NavControls", "#F59E0B", "M12 3v2m0 14v2M4.93 4.93l1.41 1.41m11.32 11.32l1.41 1.41M3 12h2m14 0h2"),
            ["shelf"] = ("NavShelf", "#A855F7", "M3 7h18v11H3V7zm4-3h10l2 3H5l2-3z"),
            ["converter"] = ("NavConverter", "#EC4899", "M4 5h16v14H4V5zm3 10l3-4 3 3 2-2 3 3"),
            ["timers"] = ("DockTimers", "#FFB020", "M12 22a9 9 0 1 0 0-18 9 9 0 0 0 0 18zm0-12v4l3 2"),
            ["stats"] = ("NavStats", "#1FA45B", "M3 13h4v8H3v-8zm7-7h4v15h-4V6zm7 4h4v11h-4V10z"),
            ["screentime"] = ("NavScreenTime", "#8B5CF6", "M3 4h18v12H3V4zm5 16h8m-4-4v4"),
            ["weather"] = ("NavWeather", "#38BDF8", "M6 16a4 4 0 0 1 0-8 5 5 0 0 1 9.7-1.2A3.5 3.5 0 1 1 18 16H6z"),
            ["links"] = ("NavLinks", "#0EA5E9", "M10 13a5 5 0 0 0 7.54.54l3-3a5 5 0 0 0-7.07-7.07l-1.72 1.71M14 11a5 5 0 0 0-7.54-.54l-3 3a5 5 0 0 0 7.07 7.07l1.71-1.71"),
            ["emoji"] = ("NavEmoji", "#F59E0B", "M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20zM8 14s1.5 2 4 2 4-2 4-2M9 9h.01M15 9h.01"),
            ["color"] = ("NavColor", "#F43F5E", "M14 4l6 6-9 9H5v-6l9-9z"),
            ["message"] = ("NavMessage", "#14B8A6", "M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z"),
            ["sounds"] = ("NavSounds", "#10B981", "M12 3v10.55c-.59-.34-1.27-.55-2-.55-2.21 0-4 1.79-4 4s1.79 4 4 4 4-1.79 4-4V7h4V3h-6z"),
            ["snippets"] = ("NavSnippets", "#6366F1", "M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8l-6-6zm-4 11l-2 2 2 2m4-4l2 2-2 2"),
            ["scratchpad"] = ("NavScratchpad", "#EAB308", "M4 4h16v16H4V4zm4 4h8m-8 4h8m-8 4h5"),
            ["notes"] = ("NavNotes", "#FBBF24", "M4 4h11l5 5v11H4V4zm10 0v5h5"),
            ["power"] = ("NavPower", "#22C55E", "M13 2L3 14h9l-1 8 10-12h-9l1-8z"),
            ["remote"] = ("PanelRemoteTitle", "#38BDF8", "M7 2h10a2 2 0 0 1 2 2v16a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2zm5 16a1 1 0 1 0 0 2 1 1 0 0 0 0-2z"),
            ["ports"] = ("PanelPortsTitle", "#F97316", "M4 7h16v3H4V7zm0 7h16v3H4v-3zm3-5v1m0 7v1"),
            ["devtools"] = ("PanelDevToolsTitle", "#A855F7", "M8 9l-4 3 4 3m8-6l4 3-4 3m-3-8l-2 10"),
            ["macros"] = ("PanelMacrosTitle", "#10B981", "M4 5h16v14H4V5zm3 4l3 3-3 3m5 0h4"),
            ["license"] = ("PanelLicenseTitle", "#FFB020", "M12 2a5 5 0 0 0-5 5v3H5v10h14V10h-2V7a5 5 0 0 0-5-5zm-3 8V7a3 3 0 0 1 6 0v3H9z")
        };

    public string Id => "home";
    public string TitleKey => "NavHome";
    public Geometry IconGeometry { get; } = Geometry.Parse("M3 10.5L12 3l9 7.5V20a1 1 0 0 1-1 1h-5v-6h-6v6H4a1 1 0 0 1-1-1z");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 370.0;
    public UIElement View => this;

    public EthiopianTimeMode TimeMode => _timeMode;

    public HomePanel(
        EthiopianCalendarService calendarService,
        TimerService timerService,
        MediaService mediaService,
        Action<string> navigateToPanel,
        Action onClockFormatChanged)
    {
        _calendarService = calendarService;
        _timerService = timerService;
        _mediaService = mediaService;
        _navigateToPanel = navigateToPanel;
        _onClockFormatChanged = onClockFormatChanged;

        InitializeComponent();
        BuildLauncherGrid();
        RefreshDisplay();
    }

    public void ApplySettings(
        bool showEthiopianDatePrimary,
        EthiopianTimeMode timeMode,
        IReadOnlyList<string>? panelOrder = null,
        IReadOnlyList<string>? enabledPanels = null)
    {
        _showEthiopianDatePrimary = showEthiopianDatePrimary;
        _timeMode = timeMode;
        if (panelOrder is not null && enabledPanels is not null)
        {
            UpdateLauncherPanels(panelOrder, enabledPanels);
        }
        RefreshDisplay();
    }

    public void UpdateLauncherPanels(IReadOnlyList<string> panelOrder, IReadOnlyList<string> enabledPanels)
    {
        _panelOrder.Clear();
        _panelOrder.AddRange(panelOrder);
        _enabledPanels.Clear();
        foreach (string id in enabledPanels)
        {
            _enabledPanels.Add(id);
        }
        BuildLauncherGrid();
    }

    public void ApplyLicenseState(LicenseState state, TrialStatus trialStatus)
    {
        _licenseState = state;
        _trialStatus = trialStatus;
        RefreshDisplay();
    }

    public void OnActivated() => RefreshDisplay();

    public void OnDeactivated()
    {
    }

    public void RefreshLocalization()
    {
        BuildLauncherGrid();
        RefreshDisplay();
    }

    private void BuildLauncherGrid()
    {
        LauncherGrid.Children.Clear();
        var loc = LocalizationService.Instance;

        foreach (string id in _panelOrder)
        {
            if (string.Equals(id, "home", StringComparison.OrdinalIgnoreCase) || !_enabledPanels.Contains(id))
            {
                continue;
            }

            if (!TileCatalog.TryGetValue(id, out (string LabelKey, string ColorHex, string Glyph) meta))
            {
                continue;
            }

            var badge = new Border
            {
                Width = 30,
                Height = 30,
                CornerRadius = new CornerRadius(8),
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(meta.ColorHex)),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 5),
                Child = new Path
                {
                    Data = Geometry.Parse(meta.Glyph),
                    Width = 14,
                    Height = 14,
                    Stretch = Stretch.Uniform,
                    Stroke = Brushes.White,
                    StrokeThickness = 1.7,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };

            var text = new TextBlock
            {
                Text = loc.GetString(meta.LabelKey),
                FontSize = 10,
                Foreground = (Brush)Application.Current.FindResource("NigatTextMutedBrush"),
                HorizontalAlignment = HorizontalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };

            var stack = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            stack.Children.Add(badge);
            stack.Children.Add(text);

            var btn = new Button
            {
                Style = (Style)Application.Current.FindResource("NigatLauncherTileStyle"),
                Margin = new Thickness(3),
                MinHeight = 64,
                Content = stack
            };
            string targetId = id;
            btn.Click += (_, _) => _navigateToPanel(targetId);
            LauncherGrid.Children.Add(btn);
        }
    }

    public void RefreshDisplay()
    {
        DateTime now = DateTime.Now;
        var loc = LocalizationService.Instance;
        bool isAmharic = loc.IsAmharic;

        if (_licenseState == LicenseState.Licensed)
        {
            TrialStatusText.Text = loc.GetString("LicensedBadge");
            TrialStatusText.Foreground = (Brush)Application.Current.FindResource("NigatStatusSuccessBrush");
        }
        else if (_licenseState == LicenseState.Grace)
        {
            TrialStatusText.Text = "Pro (Grace)";
            TrialStatusText.Foreground = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        }
        else if (_licenseState == LicenseState.TrialExpired)
        {
            TrialStatusText.Text = "Free Tier";
            TrialStatusText.Foreground = (Brush)Application.Current.FindResource("NigatStatusAlertBrush");
        }
        else if (_trialStatus.DaysRemaining <= 1)
        {
            TrialStatusText.Text = loc.GetString("TrialLastDayLabel");
            TrialStatusText.Foreground = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        }
        else
        {
            TrialStatusText.Text = loc.Format("TrialDaysLeftLabel", _trialStatus.DaysRemaining);
            TrialStatusText.Foreground = (Brush)Application.Current.FindResource("NigatTextMutedBrush");
        }

        EthiopianDate eth = EthiopianCalendarService.ToEthiopian(now);
        ClockText.Text = EthiopianCalendarService.FormatTime(now, _timeMode, isAmharic);

        string ethText = EthiopianCalendarService.FormatEthiopianDate(eth, isAmharic, loc.GetString("EthiopianEraSuffix"));
        string gregDateOnly = now.ToString("ddd, MMM d, yyyy", CultureInfo.InvariantCulture);

        if (_showEthiopianDatePrimary)
        {
            EthiopianDateText.Text = ethText;
            GregorianDateText.Text = $"{loc.GetString("GregorianPrefix")}: {gregDateOnly}";
        }
        else
        {
            EthiopianDateText.Text = gregDateOnly;
            GregorianDateText.Text = ethText;
        }

        TimeModeButton.Content = _timeMode switch
        {
            EthiopianTimeMode.Standard24h => loc.GetString("TimeMode24h"),
            EthiopianTimeMode.Standard12h => loc.GetString("TimeMode12h"),
            _ => loc.GetString("TimeModeEthiopian")
        };

        HolidayOccurrence? nextHoliday = _calendarService.GetUpcomingHoliday(now);
        if (nextHoliday is not null)
        {
            int daysAway = (nextHoliday.GregorianDate.Date - now.Date).Days;
            string name = isAmharic ? nextHoliday.NameAm : nextHoliday.NameEn;
            string when = daysAway == 0 ? loc.GetString("TodayLabel") : loc.Format("InDaysLabel", daysAway);
            HolidayText.Text = $"{name} · {when}";
        }
        else
        {
            HolidayText.Text = string.Empty;
        }

        if (_timerService.HasActivePillReadout)
        {
            int activeKinds = (_timerService.HasPomodoroActivity ? 1 : 0)
                            + (_timerService.HasCountdownActivity ? 1 : 0)
                            + (_timerService.HasStopwatchActivity ? 1 : 0);
            if (activeKinds > 1)
            {
                TimerGlanceText.Text = $"{loc.GetString("NavTimers")} · {_timerService.FormatPillDisplay()}";
            }
            else
            {
                TimerKind activeKind = _timerService.HasPomodoroActivity ? TimerKind.Pomodoro
                    : _timerService.HasCountdownActivity ? TimerKind.Countdown
                    : TimerKind.Stopwatch;
                string kindLabel = activeKind switch
                {
                    TimerKind.Pomodoro => loc.GetString("PomodoroLabel"),
                    TimerKind.Countdown => loc.GetString("CountdownLabel"),
                    _ => loc.GetString("StopwatchLabel")
                };
                TimerGlanceText.Text = $"{kindLabel} · {_timerService.FormatPillDisplay()}";
            }
        }
        else
        {
            TimerGlanceText.Text = loc.GetString("TimerIdleLabel");
        }

        MediaSnapshot media = _mediaService.Current;
        if (media.HasSession)
        {
            MiniTrackTitle.Text = string.IsNullOrWhiteSpace(media.Title) ? loc.GetString("UnknownTrackLabel") : media.Title;
            MiniTrackArtist.Text = string.IsNullOrWhiteSpace(media.Artist) ? media.Album : media.Artist;
            MiniPlayPauseBtn.Content = media.IsPlaying ? "❚❚" : "▶";
            if (media.AlbumArt is not null)
            {
                MiniAlbumArt.Source = media.AlbumArt;
                MiniFallbackArt.Visibility = Visibility.Collapsed;
            }
            else
            {
                MiniAlbumArt.Source = null;
                MiniFallbackArt.Visibility = Visibility.Visible;
            }
        }
        else
        {
            MiniTrackTitle.Text = loc.GetString("NothingPlayingLabel");
            MiniTrackArtist.Text = loc.GetString("StartMediaHint");
            MiniPlayPauseBtn.Content = "▶";
            MiniAlbumArt.Source = null;
            MiniFallbackArt.Visibility = Visibility.Visible;
        }
    }

    private void OnCycleTimeModeClick(object sender, RoutedEventArgs e)
    {
        _timeMode = _timeMode switch
        {
            EthiopianTimeMode.EthiopianTime => EthiopianTimeMode.Standard24h,
            EthiopianTimeMode.Standard24h => EthiopianTimeMode.Standard12h,
            _ => EthiopianTimeMode.EthiopianTime
        };
        RefreshDisplay();
        _onClockFormatChanged();
    }

    private void OnToggleLanguageClick(object sender, RoutedEventArgs e)
    {
        LocalizationService.Instance.ToggleLanguage();
        _onClockFormatChanged();
    }

    private void OnCalendarCardClick(object sender, MouseButtonEventArgs e) => _navigateToPanel("calendar");
    private void OnTimerGlanceClick(object sender, RoutedEventArgs e) => _navigateToPanel("timers");
    private void OnMusicGlanceClick(object sender, RoutedEventArgs e) => _navigateToPanel("music");
    private async void OnMiniPrevClick(object sender, RoutedEventArgs e) => await _mediaService.PreviousTrackAsync();
    private async void OnMiniPlayPauseClick(object sender, RoutedEventArgs e) => await _mediaService.TogglePlayPauseAsync();
    private async void OnMiniNextClick(object sender, RoutedEventArgs e) => await _mediaService.NextTrackAsync();
}
