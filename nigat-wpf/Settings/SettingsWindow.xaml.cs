using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;
using Nigat.Core;
using Nigat.Localization;
using Nigat.Services;

namespace Nigat.Settings;

/// <summary>
/// Obsidian Glass settings studio for Nigat (ንጋት).
/// Opened modelessly via Show() — never assigns Window.DialogResult so saving
/// never throws InvalidOperationException or closes the Nigat notch.
/// </summary>
public partial class SettingsWindow : Window
{

    private readonly SettingsService _settingsService;
    private readonly StartupService _startupService;
    private readonly ITrialService _trialService;
    private readonly ILicenseService _licenseService;
    private readonly NotesService _notesService;
    private readonly Func<bool> _isCurrentHotkeyRegistered;
    private readonly Action _openSetupWizardAction;
    private readonly Action _onLicenseStateChanged;

    private readonly List<PanelItemState> _panelOrderStates = [];
    private string _savedLanguage;
    private string _savedThemeId;
    private string _selectedLanguage;
    private string _selectedThemeId;
    private bool _isInitializing = true;
    private bool _closingFromSaveOrRevert;

    public SettingsWindow(
        SettingsService settingsService,
        StartupService startupService,
        ITrialService trialService,
        ILicenseService licenseService,
        NotesService notesService,
        Func<bool> isCurrentHotkeyRegistered,
        Action openSetupWizardAction,
        Action onLicenseStateChanged)
    {
        _settingsService = settingsService;
        _startupService = startupService;
        _trialService = trialService;
        _licenseService = licenseService;
        _notesService = notesService;
        _isCurrentHotkeyRegistered = isCurrentHotkeyRegistered;
        _openSetupWizardAction = openSetupWizardAction;
        _onLicenseStateChanged = onLicenseStateChanged;

        InitializeComponent();

        _savedLanguage = _settingsService.Current.Language;
        _savedThemeId = _settingsService.Current.ThemeId;
        _selectedLanguage = _savedLanguage;
        _selectedThemeId = _savedThemeId;

        LoadFromSettings(_settingsService.Current);
        _isInitializing = false;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        Win32Interop.TryEnableDarkTitleBar(hwnd);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_closingFromSaveOrRevert)
        {
            // User clicked window X without Save & Close — revert unsaved live preview only.
            LocalizationService.Instance.SetLanguage(_savedLanguage);
            ThemeService.ApplyTheme(_savedThemeId);
        }
        base.OnClosing(e);
    }

    private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && Keyboard.FocusedElement is not TextBox)
        {
            e.Handled = true;
            OnCancelClick(this, new RoutedEventArgs());
        }
    }

    private void LoadFromSettings(NigatSettings s)
    {
        _selectedLanguage = string.IsNullOrWhiteSpace(s.Language) ? "en" : s.Language;
        UpdateLanguageCardSelection();

        SelectComboByTag(CalendarCombo, s.ShowEthiopianDatePrimary ? "ethiopian" : "gregorian");
        SelectComboByTag(TimeModeCombo, s.TimeMode.ToString());

        _selectedThemeId = ThemeService.Resolve(s.ThemeId).Id;
        RebuildThemeSwatches();

        PanelOrderHelper.LoadStatesFromSettings(s, _panelOrderStates);
        RebuildPanelRows();

        PanelOrderHelper.PopulateMonitorCombo(MonitorCombo, s.MonitorDeviceName);

        HoverDelaySlider.Value = s.HoverCollapseDelayMs;
        HoverDelayValueText.Text = $"{s.HoverCollapseDelayMs} ms";

        HotkeyBox.Text = s.GlobalHotkey;
        UpdateHotkeyStatus(s.GlobalHotkey, checkRuntimeRegistration: true);

        StartupCheckBox.IsChecked = _startupService.IsEnabled();

        PowerCutCheckBox.IsChecked = s.PowerCutAlertEnabled;
        PanelOrderHelper.PopulatePercentCombo(LowBatteryCombo, [10, 15, 20, 25, 30, 35, 40], s.LowBatteryPercent);
        PanelOrderHelper.PopulatePercentCombo(CriticalBatteryCombo, [5, 8, 10, 12, 15, 20], s.CriticalBatteryPercent);

        HeaderDeviceIdText.Text = $"ID: {_licenseService.DeviceId}";
        LicenseKeyBox.Text = _licenseService.CurrentLicense?.LicenseKey ?? s.LicenseKeyStub;
        RefreshLicenseSection();
    }

    private void OnTabButtonClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button clicked)
        {
            return;
        }

        Button[] tabs = [TabGeneralButton, TabPanelsButton, TabBehaviorButton, TabPowerButton, TabLicenseButton];
        StackPanel[] pages = [PageGeneral, PagePanels, PageBehavior, PagePower, PageLicense];

        for (int i = 0; i < tabs.Length; i++)
        {
            bool active = ReferenceEquals(tabs[i], clicked);
            tabs[i].Tag = active ? "active" : null;
            pages[i].Visibility = active ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void OnLanguageCardClick(object sender, RoutedEventArgs e)
    {
        if (SaveFeedbackText is not null) SaveFeedbackText.Visibility = Visibility.Collapsed;
        _selectedLanguage = ReferenceEquals(sender, LangAmharicButton) ? "am" : "en";
        UpdateLanguageCardSelection();

        if (_isInitializing)
        {
            return;
        }

        LocalizationService.Instance.SetLanguage(_selectedLanguage);
        RebuildPanelRows();
        string currentMon = (MonitorCombo.SelectedItem as ComboBoxItem)?.Tag as string ?? string.Empty;
        PanelOrderHelper.PopulateMonitorCombo(MonitorCombo, currentMon);
        UpdateHotkeyStatus(HotkeyBox.Text, checkRuntimeRegistration: false);
        RefreshLicenseSection();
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

    private void RebuildThemeSwatches()
    {
        ThemeSwatchesHost.Children.Clear();

        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        Brush subtle = (Brush)Application.Current.FindResource("NigatCardBorderBrush");
        Brush textPrimary = (Brush)Application.Current.FindResource("NigatTextPrimaryBrush");
        Brush headerBg = (Brush)Application.Current.FindResource("NigatHeaderPillBrush");

        NigatThemeDefinition active = ThemeService.Resolve(_selectedThemeId);
        ActiveThemeNameText.Text = active.Name;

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
                if (SaveFeedbackText is not null) SaveFeedbackText.Visibility = Visibility.Collapsed;
                _selectedThemeId = targetId;
                ThemeService.ApplyTheme(targetId);
                RebuildThemeSwatches();
                UpdateLanguageCardSelection();
                RefreshLicenseSection();
                UpdateHotkeyStatus(HotkeyBox.Text, checkRuntimeRegistration: false);
            };

            ThemeSwatchesHost.Children.Add(btn);
        }
    }

    private void RefreshLicenseSection()
    {
        var loc = LocalizationService.Instance;
        LicenseState state = _licenseService.EvaluateOverallState(_trialService, DateTime.UtcNow, out TrialStatus trial);
        StoredLicenseRecord? lic = _licenseService.CurrentLicense;
        StoredCloudEntitlement? cloud = _licenseService.CurrentCloudEntitlement;

        Brush successBrush = (Brush)Application.Current.FindResource("NigatStatusSuccessBrush");
        Brush goldBrush = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        Brush alertBrush = (Brush)Application.Current.FindResource("NigatStatusAlertBrush");
        Brush primaryBrush = (Brush)Application.Current.FindResource("NigatTextPrimaryBrush");

        if (state == LicenseState.Licensed && (lic is not null || cloud is not null))
        {
            string buyer = lic?.Buyer ?? cloud?.BuyerName ?? "Pro Subscriber";
            string edition = lic?.Edition ?? cloud?.PlanTier ?? "Pro";
            LicenseStatusText.Text = loc.Format("LicenseActivatedMessage", buyer, edition);
            LicenseStatusText.Foreground = successBrush;
            LicenseInstructionsText.Text = loc.Format("TrayLicensedStatus", buyer);
            HeaderTierBadge.Text = $"Pro · {edition}";
            HeaderTierBadge.Foreground = successBrush;
            DeactivateLicenseButton.Visibility = lic is not null ? Visibility.Visible : Visibility.Collapsed;
        }
        else if (state == LicenseState.Grace)
        {
            LicenseStatusText.Text = "Pro (Offline Grace · 72h) — Sync Cloud Status to refresh";
            LicenseStatusText.Foreground = goldBrush;
            LicenseInstructionsText.Text = loc.Format(
                "PurchaseInstructions",
                LicenseService.LicensePriceEtb,
                LicenseService.SupportTelegramHandle);
            HeaderTierBadge.Text = "Pro Grace";
            HeaderTierBadge.Foreground = goldBrush;
            DeactivateLicenseButton.Visibility = Visibility.Collapsed;
        }
        else if (state == LicenseState.TrialExpired)
        {
            string summary = loc.Format("TrialExpiredUsage", trial.DaysUsed);
            if (trial.IsClockTampered)
            {
                summary = $"{summary} · {loc.GetString("TrialClockTamperedNote")}";
            }
            LicenseStatusText.Text = $"Free Tier (Clock & Calendar) · {summary}";
            LicenseStatusText.Foreground = alertBrush;
            LicenseInstructionsText.Text = loc.Format(
                "PurchaseInstructions",
                LicenseService.LicensePriceEtb,
                LicenseService.SupportTelegramHandle);
            HeaderTierBadge.Text = "Free Tier";
            HeaderTierBadge.Foreground = alertBrush;
            DeactivateLicenseButton.Visibility = Visibility.Collapsed;
        }
        else
        {
            LicenseStatusText.Text = loc.Format("TrayTrialStatus", trial.DaysRemaining);
            LicenseStatusText.Foreground = primaryBrush;
            LicenseInstructionsText.Text = loc.Format(
                "PurchaseInstructions",
                LicenseService.LicensePriceEtb,
                LicenseService.SupportTelegramHandle);
            HeaderTierBadge.Text = $"Trial · {trial.DaysRemaining}d";
            HeaderTierBadge.Foreground = goldBrush;
            DeactivateLicenseButton.Visibility = Visibility.Collapsed;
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

    private void OnHotkeyBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isInitializing)
        {
            return;
        }

        UpdateHotkeyStatus(HotkeyBox.Text, checkRuntimeRegistration: false);
    }

    private void UpdateHotkeyStatus(string candidate, bool checkRuntimeRegistration)
    {
        if (HotkeyStatusText is null)
        {
            return;
        }

        var loc = LocalizationService.Instance;
        bool validFormat = GlobalHotkeyParser.TryParse(candidate, out _, out _, out string normalized);
        bool runtimeOk = !checkRuntimeRegistration || _isCurrentHotkeyRegistered();

        if (validFormat && runtimeOk)
        {
            HotkeyStatusText.Text = $"{loc.GetString("HotkeyRegisteredStatus")}: {normalized}";
            HotkeyStatusText.Foreground = (Brush)Application.Current.FindResource("NigatStatusSuccessBrush");
        }
        else
        {
            HotkeyStatusText.Text = loc.GetString("HotkeyUnavailableStatus");
            HotkeyStatusText.Foreground = (Brush)Application.Current.FindResource("NigatStatusAlertBrush");
        }
    }

    private void OnResetHotkeyClick(object sender, RoutedEventArgs e)
    {
        HotkeyBox.Text = NigatSettings.DefaultHotkey;
    }

    private void OnActivateLicenseClick(object sender, RoutedEventArgs e)
    {
        var loc = LocalizationService.Instance;
        LicenseVerificationResult result = _licenseService.Activate(LicenseKeyBox.Text);
        if (result.Status == LicenseValidationStatus.Valid && result.Payload is not null)
        {
            LicenseKeyBox.Text = result.NormalizedKey;
            _settingsService.Update(s => s.LicenseKeyStub = result.NormalizedKey);
            LicenseFeedbackText.Foreground = (Brush)Application.Current.FindResource("NigatStatusSuccessBrush");
            LicenseFeedbackText.Text = loc.Format("LicenseActivatedMessage", result.Payload.Buyer, result.Payload.Edition);
            RefreshLicenseSection();
            _onLicenseStateChanged();
            return;
        }

        LicenseFeedbackText.Foreground = (Brush)Application.Current.FindResource("NigatStatusAlertBrush");
        LicenseFeedbackText.Text = result.Status switch
        {
            LicenseValidationStatus.InvalidChecksum => loc.GetString("LicenseInvalidChecksum"),
            LicenseValidationStatus.InvalidSignature => loc.GetString("LicenseInvalidSignature"),
            LicenseValidationStatus.Expired => "This subscription key has expired.",
            LicenseValidationStatus.Revoked => loc.GetString("LicenseRevokedMessage"),
            _ => loc.GetString("LicenseInvalidFormat")
        };
    }

    private void OnDeactivateLicenseClick(object sender, RoutedEventArgs e)
    {
        _licenseService.Deactivate();
        LicenseKeyBox.Text = string.Empty;
        _settingsService.Update(s => s.LicenseKeyStub = string.Empty);
        LicenseFeedbackText.Text = string.Empty;
        RefreshLicenseSection();
        _onLicenseStateChanged();
    }

    private void OnExportDataClick(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            FileName = DataExportService.BuildDefaultExportFileName(),
            Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
        };

        if (dialog.ShowDialog() == true)
        {
            DataExportService.ExportToFile(_notesService, dialog.FileName);
            LicenseFeedbackText.Foreground = (Brush)Application.Current.FindResource("NigatStatusSuccessBrush");
            LicenseFeedbackText.Text = LocalizationService.Instance.Format(
                "ExportSuccessLabel",
                System.IO.Path.GetFileName(dialog.FileName));
        }
    }

    private void OnApplyClick(object sender, RoutedEventArgs e)
    {
        SaveChanges(closeAfterSave: false);
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        SaveChanges(closeAfterSave: true);
    }

    private void SaveChanges(bool closeAfterSave)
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

        _startupService.SetEnabled(StartupCheckBox.IsChecked == true);

        string candidateKey = LicenseKeyBox.Text?.Trim() ?? string.Empty;
        if (!string.IsNullOrEmpty(candidateKey) &&
            !string.Equals(candidateKey, _licenseService.CurrentLicense?.LicenseKey, StringComparison.OrdinalIgnoreCase))
        {
            LicenseVerificationResult actResult = _licenseService.Activate(candidateKey);
            if (actResult.Status == LicenseValidationStatus.Valid)
            {
                candidateKey = actResult.NormalizedKey;
                _onLicenseStateChanged();
            }
        }

        string themeId = ThemeService.Resolve(_selectedThemeId).Id;

        _settingsService.Update(s =>
        {
            s.Language = lang;
            s.ThemeId = themeId;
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
            s.LicenseKeyStub = _licenseService.CurrentLicense?.LicenseKey ?? candidateKey;
        });

        _savedLanguage = lang;
        _savedThemeId = themeId;
        SaveFeedbackText.Visibility = Visibility.Visible;

        if (closeAfterSave)
        {
            _closingFromSaveOrRevert = true;
            Close();
        }
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        LocalizationService.Instance.SetLanguage(_savedLanguage);
        ThemeService.ApplyTheme(_savedThemeId);
        _closingFromSaveOrRevert = true;
        Close();
    }

    private void OnRunSetupWizardClick(object sender, RoutedEventArgs e)
    {
        LocalizationService.Instance.SetLanguage(_savedLanguage);
        ThemeService.ApplyTheme(_savedThemeId);
        _closingFromSaveOrRevert = true;
        Close();
        _openSetupWizardAction();
    }

    private static void SelectComboByTag(ComboBox combo, string tagValue)
    {
        foreach (object item in combo.Items)
        {
            if (item is ComboBoxItem cbi &&
                cbi.Tag is string tag &&
                string.Equals(tag, tagValue, StringComparison.OrdinalIgnoreCase))
            {
                combo.SelectedItem = cbi;
                return;
            }
        }
    }
}
