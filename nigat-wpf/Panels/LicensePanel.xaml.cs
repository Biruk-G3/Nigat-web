using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using Nigat.Localization;
using Nigat.Services;

namespace Nigat.Panels;

/// <summary>
/// Displays trial / Freemium / Pro subscription status, anonymized Device ID,
/// instant cloud sync button, offline key activation, and unrestricted data export.
/// </summary>
public partial class LicensePanel : UserControl, IPanel
{
    private readonly ILicenseService _licenseService;
    private readonly CloudSyncService? _cloudSyncService;
    private readonly NotesService _notesService;
    private readonly Action _onLicenseStateChanged;

    private TrialStatus _latestTrialStatus = new(true, false, 7, 0, false, DateTime.UtcNow);
    private LicenseState _latestLicenseState = LicenseState.TrialExpired;

    public string Id => "license";
    public string TitleKey => "PanelLicenseTitle";
    public Geometry IconGeometry { get; } = Geometry.Parse("M12 2a5 5 0 0 0-5 5v3H5v10h14V10h-2V7a5 5 0 0 0-5-5zm-3 8V7a3 3 0 0 1 6 0v3H9z");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 370.0;
    public UIElement View => this;

    public LicensePanel(
        ILicenseService licenseService,
        NotesService notesService,
        Action onLicenseStateChanged,
        CloudSyncService? cloudSyncService = null)
    {
        _licenseService = licenseService;
        _notesService = notesService;
        _onLicenseStateChanged = onLicenseStateChanged;
        _cloudSyncService = cloudSyncService;

        InitializeComponent();
        RefreshDisplay();
    }

    public void UpdateTrialStatus(TrialStatus status, LicenseState state = LicenseState.TrialExpired)
    {
        _latestTrialStatus = status;
        _latestLicenseState = state;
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
        DeviceIdText.Text = _licenseService.DeviceId;

        if (_latestLicenseState == LicenseState.Licensed)
        {
            StatusDot.Fill = (Brush)Application.Current.FindResource("NigatStatusSuccessBrush");
            HeaderTitleText.Text = loc.GetString("LicensedBadge");
            string buyer = _licenseService.CurrentLicense?.Buyer
                ?? _licenseService.CurrentCloudEntitlement?.BuyerName
                ?? "Pro Subscriber";
            string tier = _licenseService.CurrentCloudEntitlement?.PlanTier ?? _licenseService.CurrentLicense?.Edition ?? "Pro";
            UsageSummaryText.Text = $"Pro active for {buyer} ({tier}). All Developer Tools & Phone Remote unlocked.";
        }
        else if (_latestLicenseState == LicenseState.Grace)
        {
            StatusDot.Fill = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
            HeaderTitleText.Text = "Pro (Offline Grace)";
            UsageSummaryText.Text = "Offline grace window active (72h). Connect to Wi-Fi and click Sync Cloud Status to refresh.";
        }
        else if (_latestLicenseState == LicenseState.Trial)
        {
            StatusDot.Fill = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
            HeaderTitleText.Text = loc.Format("TrialRemainingLabel", _latestTrialStatus.DaysRemaining);
            UsageSummaryText.Text = $"7-day full Pro trial active ({_latestTrialStatus.DaysRemaining}d remaining). Share Device ID to upgrade anytime.";
        }
        else
        {
            StatusDot.Fill = (Brush)Application.Current.FindResource("NigatStatusAlertBrush");
            HeaderTitleText.Text = loc.GetString("TrialExpiredTitle");
            string usage = loc.Format("TrialExpiredUsage", _latestTrialStatus.DaysUsed);
            if (_latestTrialStatus.IsClockTampered)
            {
                usage = $"{usage} · {loc.GetString("TrialClockTamperedNote")}";
            }
            UsageSummaryText.Text = $"{usage} Free Clock & Ethiopian Calendar remain unlocked.";
        }

        InstructionsText.Text = loc.Format(
            "PurchaseInstructions",
            LicenseService.LicensePriceEtb,
            LicenseService.SupportTelegramHandle);

        KeyPlaceholder.Visibility = string.IsNullOrEmpty(LicenseKeyBox.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void OnKeyTextChanged(object sender, TextChangedEventArgs e)
    {
        KeyPlaceholder.Visibility = string.IsNullOrEmpty(LicenseKeyBox.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;
        StatusFeedbackText.Text = string.Empty;
    }

    private void OnCopyDeviceIdClick(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(_licenseService.DeviceId);
            StatusFeedbackText.Foreground = (Brush)Application.Current.FindResource("NigatStatusSuccessBrush");
            StatusFeedbackText.Text = $"Copied Device ID ({_licenseService.DeviceId}). Send via Telegram to activate Pro.";
        }
        catch
        {
        }
    }

    private async void OnSyncCloudClick(object sender, RoutedEventArgs e)
    {
        if (_cloudSyncService is null)
        {
            StatusFeedbackText.Foreground = (Brush)Application.Current.FindResource("NigatTextMutedBrush");
            StatusFeedbackText.Text = "Cloud sync service unavailable.";
            return;
        }

        SyncCloudButton.IsEnabled = false;
        StatusFeedbackText.Foreground = (Brush)Application.Current.FindResource("NigatTextMutedBrush");
        StatusFeedbackText.Text = "Checking subscription status...";

        try
        {
            bool ok = await _cloudSyncService.SyncAsync(_latestTrialStatus);
            StatusFeedbackText.Foreground = (Brush)Application.Current.FindResource(
                ok ? "NigatStatusSuccessBrush" : "NigatStatusAlertBrush");
            StatusFeedbackText.Text = _cloudSyncService.LastSyncMessage;
            _onLicenseStateChanged();
            RefreshDisplay();
        }
        finally
        {
            SyncCloudButton.IsEnabled = true;
        }
    }

    private void OnActivateClick(object sender, RoutedEventArgs e)
    {
        var loc = LocalizationService.Instance;
        LicenseVerificationResult result = _licenseService.Activate(LicenseKeyBox.Text);

        if (result.Status == LicenseValidationStatus.Valid && result.Payload is not null)
        {
            StatusFeedbackText.Foreground = (Brush)Application.Current.FindResource("NigatStatusSuccessBrush");
            StatusFeedbackText.Text = loc.Format("LicenseActivatedMessage", result.Payload.Buyer, result.Payload.Edition);
            _onLicenseStateChanged();
            RefreshDisplay();
            return;
        }

        StatusFeedbackText.Foreground = (Brush)Application.Current.FindResource("NigatStatusAlertBrush");
        StatusFeedbackText.Text = result.Status switch
        {
            LicenseValidationStatus.InvalidChecksum => loc.GetString("LicenseInvalidChecksum"),
            LicenseValidationStatus.InvalidSignature => loc.GetString("LicenseInvalidSignature"),
            LicenseValidationStatus.Expired => "This subscription key has expired.",
            LicenseValidationStatus.Revoked => loc.GetString("LicenseRevokedMessage"),
            _ => loc.GetString("LicenseInvalidFormat")
        };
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
            StatusFeedbackText.Foreground = (Brush)Application.Current.FindResource("NigatStatusSuccessBrush");
            StatusFeedbackText.Text = LocalizationService.Instance.Format(
                "ExportSuccessLabel",
                Path.GetFileName(dialog.FileName));
        }
    }

    private void OnToggleLanguageClick(object sender, RoutedEventArgs e)
    {
        LocalizationService.Instance.ToggleLanguage();
        RefreshDisplay();
    }
}
