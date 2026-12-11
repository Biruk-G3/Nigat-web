using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using Nigat.Core;
using Nigat.Localization;
using Nigat.Services;

namespace Nigat.Settings;

/// <summary>
/// Sleek 3-step Obsidian Glass onboarding wizard for Nigat (ንጋት).
/// Matches SettingsWindow 1:1 for all 27 draggable panels, themes, monitor/hover/hotkey,
/// and power settings so anything configured in Setup carries seamlessly into Settings &amp; Home/Dock.
/// </summary>
public partial class FirstLaunchWindow : Window
{
    private readonly SettingsService _settingsService;
    private readonly StartupService _startupService;
    private readonly ILicenseService? _licenseService;
    private readonly Action? _onLicenseStateChanged;
    private readonly List<PanelItemState> _panelOrderStates = [];
    private string _savedLanguage;
    private string _savedThemeId;
    private string _selectedLanguage;
    private string _selectedThemeId;
    private int _currentStep = 1;
    private bool _isInitializing = true;
    private bool _closingFromSaveOrSkip;

    public FirstLaunchWindow(
        SettingsService settingsService,
        StartupService startupService,
        ILicenseService? licenseService = null,
        Action? onLicenseStateChanged = null)
    {
        _settingsService = settingsService;
        _startupService = startupService;
        _licenseService = licenseService;
        _onLicenseStateChanged = onLicenseStateChanged;

        NigatSettings s = _settingsService.Current;
        _savedLanguage = string.IsNullOrWhiteSpace(s.Language) ? "en" : s.Language;
        _savedThemeId = ThemeService.Resolve(s.ThemeId).Id;
        _selectedLanguage = _savedLanguage;
        _selectedThemeId = _savedThemeId;

        InitializeComponent();

        UpdateLanguageCardSelection();
        PanelOrderHelper.SelectComboByTag(CalendarCombo, s.ShowEthiopianDatePrimary ? "ethiopian" : "gregorian");
        PanelOrderHelper.SelectComboByTag(TimeModeCombo, s.TimeMode.ToString());

        PanelOrderHelper.LoadStatesFromSettings(s, _panelOrderStates);
        RebuildPanelRows();
        RebuildThemeSwatches();

        PanelOrderHelper.PopulateMonitorCombo(MonitorCombo, s.MonitorDeviceName);
        HoverDelaySlider.Value = s.HoverCollapseDelayMs;
        HoverDelayValueText.Text = $"{s.HoverCollapseDelayMs} ms";
        HotkeyBox.Text = s.GlobalHotkey;
        StartupCheckBox.IsChecked = _startupService.IsEnabled();

        PowerCutCheckBox.IsChecked = s.PowerCutAlertEnabled;
        PanelOrderHelper.PopulatePercentCombo(LowBatteryCombo, [10, 15, 20, 25, 30, 35, 40], s.LowBatteryPercent);
        PanelOrderHelper.PopulatePercentCombo(CriticalBatteryCombo, [5, 8, 10, 12, 15, 20], s.CriticalBatteryPercent);

        LicenseKeyBox.Text = _licenseService?.CurrentLicense?.LicenseKey ?? s.LicenseKeyStub;

        SetStep(1);
        _isInitializing = false;
        RefreshLivePreview();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        Win32Interop.TryEnableDarkTitleBar(hwnd);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_closingFromSaveOrSkip)
        {
            LocalizationService.Instance.SetLanguage(_savedLanguage);
            ThemeService.ApplyTheme(_savedThemeId);
        }
        base.OnClosing(e);
    }

    private void OnStepPillClick(object sender, RoutedEventArgs e)
    {
        if (ReferenceEquals(sender, Step1PillButton)) SetStep(1);
        else if (ReferenceEquals(sender, Step2PillButton)) SetStep(2);
        else if (ReferenceEquals(sender, Step3PillButton)) SetStep(3);
    }

    private void OnBackClick(object sender, RoutedEventArgs e)
    {
        if (_currentStep > 1)
        {
            SetStep(_currentStep - 1);
        }
    }

    private void OnNextClick(object sender, RoutedEventArgs e)
    {
        if (_currentStep < 3)
        {
            SetStep(_currentStep + 1);
        }
    }

    private void SetStep(int step)
    {
        _currentStep = Math.Clamp(step, 1, 3);

        Step1Panel.Visibility = _currentStep == 1 ? Visibility.Visible : Visibility.Collapsed;
        Step2Panel.Visibility = _currentStep == 2 ? Visibility.Visible : Visibility.Collapsed;
        Step3Panel.Visibility = _currentStep == 3 ? Visibility.Visible : Visibility.Collapsed;

        BackButton.Visibility = _currentStep > 1 ? Visibility.Visible : Visibility.Collapsed;
        NextButton.Visibility = _currentStep < 3 ? Visibility.Visible : Visibility.Collapsed;
        FinishButton.Visibility = _currentStep == 3 ? Visibility.Visible : Visibility.Collapsed;

        UpdateStepPillVisuals();
    }

    private void UpdateStepPillVisuals()
    {
        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        Brush border = (Brush)Application.Current.FindResource("NigatCardBorderBrush");
        Brush dockHover = (Brush)Application.Current.FindResource("NigatDockHoverBrush");
        Brush cardBg = (Brush)Application.Current.FindResource("NigatCardBackgroundBrush");
        Brush primary = (Brush)Application.Current.FindResource("NigatTextPrimaryBrush");
        Brush muted = (Brush)Application.Current.FindResource("NigatTextMutedBrush");

        Button[] pills = [Step1PillButton, Step2PillButton, Step3PillButton];
        for (int i = 0; i < pills.Length; i++)
        {
            bool active = (i + 1) == _currentStep;
            bool done = (i + 1) < _currentStep;
            pills[i].BorderBrush = active ? gold : border;
            pills[i].Background = active ? dockHover : cardBg;
            pills[i].Foreground = active ? gold : (done ? primary : muted);
            pills[i].FontWeight = active ? FontWeights.SemiBold : FontWeights.Medium;
        }
    }

    private void OnLanguageCardClick(object sender, RoutedEventArgs e)
    {
        _selectedLanguage = ReferenceEquals(sender, LangAmharicButton) ? "am" : "en";
        UpdateLanguageCardSelection();

        if (!_isInitializing)
        {
            LocalizationService.Instance.SetLanguage(_selectedLanguage);
            RebuildPanelRows();
            string currentMon = (MonitorCombo.SelectedItem as ComboBoxItem)?.Tag as string ?? string.Empty;
            PanelOrderHelper.PopulateMonitorCombo(MonitorCombo, currentMon);
            RefreshLivePreview();
        }
    }

    private void UpdateLanguageCardSelection()
    {
        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        Brush border = (Brush)Application.Current.FindResource("NigatCardBorderBrush");
        Brush dockHover = (Brush)Application.Current.FindResource("NigatDockHoverBrush");
        Brush cardBg = (Brush)Application.Current.FindResource("NigatCardBackgroundBrush");

        bool isAm = string.Equals(_selectedLanguage, "am", StringComparison.OrdinalIgnoreCase);

        LangEnglishButton.BorderBrush = isAm ? border : gold;
        LangEnglishButton.Background = isAm ? cardBg : dockHover;

        LangAmharicButton.BorderBrush = isAm ? gold : border;
        LangAmharicButton.Background = isAm ? dockHover : cardBg;
    }

    private void OnPreviewSettingChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitializing)
        {
            RefreshLivePreview();
        }
    }

    private void RefreshLivePreview()
    {
        if (PreviewDateText is null || PreviewPillText is null)
        {
            return;
        }

        bool isAmharic = string.Equals(_selectedLanguage, "am", StringComparison.OrdinalIgnoreCase);
        bool ethiopianPrimary = string.Equals(
            (CalendarCombo.SelectedItem as ComboBoxItem)?.Tag as string,
            "ethiopian",
            StringComparison.OrdinalIgnoreCase);

        EthiopianTimeMode timeMode = EthiopianTimeMode.EthiopianTime;
        if (TimeModeCombo.SelectedItem is ComboBoxItem tmItem &&
            tmItem.Tag is string tmTag &&
            Enum.TryParse(tmTag, out EthiopianTimeMode parsed))
        {
            timeMode = parsed;
        }

        DateTime now = DateTime.Now;
        PreviewPillText.Text = EthiopianCalendarService.FormatTime(now, timeMode, isAmharic);

        if (ethiopianPrimary)
        {
            EthiopianDate eth = EthiopianCalendarService.ToEthiopian(now);
            string era = LocalizationService.Instance.GetString("EthiopianEraSuffix");
            PreviewDateText.Text = EthiopianCalendarService.FormatEthiopianDate(eth, isAmharic, era);
        }
        else
        {
            PreviewDateText.Text = now.ToString("ddd, MMM d, yyyy", CultureInfo.InvariantCulture);
        }
    }

    private void RebuildThemeSwatches()
    {
        ThemeSwatchesHost.Children.Clear();

        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        Brush subtle = (Brush)Application.Current.FindResource("NigatCardBorderBrush");
        Brush textPrimary = (Brush)Application.Current.FindResource("NigatTextPrimaryBrush");
        Brush headerBg = (Brush)Application.Current.FindResource("NigatHeaderPillBrush");

        ActiveThemeNameText.Text = ThemeService.Resolve(_selectedThemeId).Name;

        foreach (NigatThemeDefinition theme in ThemeService.Themes)
        {
            bool selected = string.Equals(theme.Id, _selectedThemeId, StringComparison.OrdinalIgnoreCase);

            var content = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            content.Children.Add(new Ellipse
            {
                Width = 11,
                Height = 11,
                Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(theme.AccentHex)),
                Margin = new Thickness(0, 0, 7, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            content.Children.Add(new TextBlock
            {
                Text = theme.Name,
                FontSize = 11.5,
                FontWeight = selected ? FontWeights.SemiBold : FontWeights.Normal,
                Foreground = selected ? gold : textPrimary,
                VerticalAlignment = VerticalAlignment.Center
            });

            var btn = new Button
            {
                Style = (Style)Application.Current.FindResource("NigatSecondaryButtonStyle"),
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(0, 0, 8, 8),
                Background = headerBg,
                BorderBrush = selected ? gold : subtle,
                BorderThickness = new Thickness(selected ? 1.5 : 1),
                Content = content
            };

            string targetId = theme.Id;
            btn.Click += (_, _) =>
            {
                _selectedThemeId = targetId;
                ThemeService.ApplyTheme(targetId);
                RebuildThemeSwatches();
                UpdateLanguageCardSelection();
                UpdateStepPillVisuals();
                RebuildPanelRows();
            };

            ThemeSwatchesHost.Children.Add(btn);
        }
    }

    private void RebuildPanelRows()
    {
        PanelOrderHelper.BuildDraggablePanelRows(PanelsListHost, _panelOrderStates, UpdatePanelCountBadge);
    }

    private void UpdatePanelCountBadge()
    {
        if (EnabledPanelsCountText is null)
        {
            return;
        }

        int enabled = _panelOrderStates.Count(p => p.Enabled);
        EnabledPanelsCountText.Text = $"{enabled} of {_panelOrderStates.Count} tools enabled · synced with Home & Dock";
    }

    private void OnEnableAllPanelsClick(object sender, RoutedEventArgs e)
    {
        PanelOrderHelper.SetAllEnabled(_panelOrderStates, coreOnly: false);
        RebuildPanelRows();
    }

    private void OnCoreOnlyPanelsClick(object sender, RoutedEventArgs e)
    {
        PanelOrderHelper.SetAllEnabled(_panelOrderStates, coreOnly: true);
        RebuildPanelRows();
    }

    private void OnHoverDelayChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (HoverDelayValueText is not null)
        {
            int rounded = (int)Math.Round(e.NewValue / 25.0) * 25;
            HoverDelayValueText.Text = $"{rounded} ms";
        }
    }

    private void OnHotkeyBoxPreviewKeyDown(object sender, KeyEventArgs e)
    {
        Key key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin)
        {
            return;
        }

        ModifierKeys mods = Keyboard.Modifiers;
        if (mods == ModifierKeys.None)
        {
            return;
        }

        string? keyToken = key switch
        {
            >= Key.A and <= Key.Z => key.ToString().ToUpperInvariant(),
            >= Key.D0 and <= Key.D9 => ((char)('0' + (key - Key.D0))).ToString(),
            >= Key.F1 and <= Key.F12 => key.ToString().ToUpperInvariant(),
            Key.Space => "Space",
            Key.Tab => "Tab",
            Key.Insert => "Insert",
            Key.Delete => "Delete",
            Key.Home => "Home",
            Key.End => "End",
            _ => null
        };

        if (keyToken is null)
        {
            return;
        }

        e.Handled = true;

        var parts = new List<string>(4);
        if ((mods & ModifierKeys.Control) != 0) parts.Add("Ctrl");
        if ((mods & ModifierKeys.Alt) != 0) parts.Add("Alt");
        if ((mods & ModifierKeys.Shift) != 0) parts.Add("Shift");
        if ((mods & ModifierKeys.Windows) != 0) parts.Add("Win");
        parts.Add(keyToken);

        string candidate = string.Join('+', parts);
        if (GlobalHotkeyParser.TryParse(candidate, out _, out _, out string normalized))
        {
            HotkeyBox.Text = normalized;
            HotkeyBox.CaretIndex = HotkeyBox.Text.Length;
        }
    }

    private void OnResetHotkeyClick(object sender, RoutedEventArgs e)
    {
        HotkeyBox.Text = NigatSettings.DefaultHotkey;
    }

    private void OnSkipClick(object sender, RoutedEventArgs e)
    {
        LocalizationService.Instance.SetLanguage(_savedLanguage);
        ThemeService.ApplyTheme(_savedThemeId);
        _settingsService.Update(s => s.FirstLaunchCompleted = true);
        _closingFromSaveOrSkip = true;
        Close();
    }

    private void OnFinishClick(object sender, RoutedEventArgs e)
    {
        string lang = _selectedLanguage;
        bool ethiopianPrimary = string.Equals(
            (CalendarCombo.SelectedItem as ComboBoxItem)?.Tag as string,
            "ethiopian",
            StringComparison.OrdinalIgnoreCase);

        EthiopianTimeMode timeMode = EthiopianTimeMode.EthiopianTime;
        if (TimeModeCombo.SelectedItem is ComboBoxItem tmItem &&
            tmItem.Tag is string tmTag &&
            Enum.TryParse(tmTag, out EthiopianTimeMode parsedMode))
        {
            timeMode = parsedMode;
        }

        int hoverDelayMs = (int)Math.Round(HoverDelaySlider.Value / 25.0) * 25;
        string monitorDevice = (MonitorCombo.SelectedItem as ComboBoxItem)?.Tag as string ?? string.Empty;
        int lowPct = (LowBatteryCombo.SelectedItem as ComboBoxItem)?.Tag is int lp ? lp : 20;
        int critPct = (CriticalBatteryCombo.SelectedItem as ComboBoxItem)?.Tag is int cp ? cp : 10;

        string hotkey = GlobalHotkeyParser.TryParse(HotkeyBox.Text, out _, out _, out string normalizedHotkey)
            ? normalizedHotkey
            : _settingsService.Current.GlobalHotkey;

        string keyText = LicenseKeyBox.Text?.Trim() ?? string.Empty;
        if (!string.IsNullOrEmpty(keyText) &&
            _licenseService is not null &&
            !string.Equals(keyText, _licenseService.CurrentLicense?.LicenseKey, StringComparison.OrdinalIgnoreCase))
        {
            LicenseVerificationResult result = _licenseService.Activate(keyText);
            if (result.Status != LicenseValidationStatus.Valid)
            {
                var loc = LocalizationService.Instance;
                LicenseFeedbackText.Text = result.Status switch
                {
                    LicenseValidationStatus.InvalidChecksum => loc.GetString("LicenseInvalidChecksum"),
                    LicenseValidationStatus.InvalidSignature => loc.GetString("LicenseInvalidSignature"),
                    LicenseValidationStatus.Expired => "This subscription key has expired.",
                    LicenseValidationStatus.Revoked => loc.GetString("LicenseRevokedMessage"),
                    _ => loc.GetString("LicenseInvalidFormat")
                };
                SetStep(3);
                return;
            }

            keyText = result.NormalizedKey;
            _onLicenseStateChanged?.Invoke();
        }

        _startupService.SetEnabled(StartupCheckBox.IsChecked == true);

        string resolvedThemeId = ThemeService.Resolve(_selectedThemeId).Id;

        _settingsService.Update(s =>
        {
            s.Language = lang;
            s.ThemeId = resolvedThemeId;
            s.ShowEthiopianDatePrimary = ethiopianPrimary;
            s.TimeMode = timeMode;
            s.PanelOrder = _panelOrderStates.Select(p => p.Id).ToList();
            s.EnabledPanels = _panelOrderStates.Where(p => p.Enabled).Select(p => p.Id).ToList();
            s.HoverCollapseDelayMs = hoverDelayMs;
            s.MonitorDeviceName = monitorDevice;
            s.PowerCutAlertEnabled = PowerCutCheckBox.IsChecked == true;
            s.LowBatteryPercent = lowPct;
            s.CriticalBatteryPercent = critPct;
            s.GlobalHotkey = hotkey;
            s.FirstLaunchCompleted = true;
            s.LicenseKeyStub = _licenseService?.CurrentLicense?.LicenseKey ?? keyText;
        });

        _savedLanguage = lang;
        _savedThemeId = resolvedThemeId;
        _closingFromSaveOrSkip = true;
        Close();
    }
}
