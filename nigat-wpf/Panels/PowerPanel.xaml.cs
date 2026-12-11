using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Nigat.Localization;
using Nigat.Services;

namespace Nigat.Panels;

public partial class PowerPanel : UserControl, IPanel
{
    private readonly PowerService _powerService;
    private readonly Action? _onSettingsChanged;

    public string Id => "power";
    public string TitleKey => "DockPower";
    public Geometry IconGeometry { get; } = Geometry.Parse("M13 2L4 14h7l-1 8 9-12h-7l1-8z");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 370.0;
    public UIElement View => this;

    public PowerPanel(PowerService powerService, Action? onSettingsChanged = null)
    {
        _powerService = powerService;
        _onSettingsChanged = onSettingsChanged;
        InitializeComponent();
        RefreshDisplay();
    }

    public void OnActivated()
    {
        _powerService.RefreshFromSystem();
        RefreshDisplay();
    }

    public void OnDeactivated()
    {
    }

    public void RefreshLocalization() => RefreshDisplay();

    public void RefreshDisplay()
    {
        PowerSnapshot snap = _powerService.Current;
        var loc = LocalizationService.Instance;

        Brush green = (Brush)Application.Current.FindResource("NigatStatusSuccessBrush");
        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        Brush red = (Brush)Application.Current.FindResource("NigatStatusAlertBrush");

        if (!snap.HasBattery)
        {
            StatusDot.Fill = green;
            PowerStateText.Text = loc.GetString("AcPowerNoBattery");
            PercentText.Text = "AC";
            TimeRemainingText.Text = string.Empty;
            BatteryFill.Width = Math.Max(0.0, ExpandedWidth - 40.0);
            BatteryFill.Background = green;
        }
        else
        {
            PercentText.Text = $"{snap.BatteryPercent}%";

            if (snap.IsOnAcPower)
            {
                StatusDot.Fill = green;
                PowerStateText.Text = snap.IsCharging
                    ? loc.GetString("ChargingLabel")
                    : loc.GetString("PluggedInLabel");
                BatteryFill.Background = green;
                TimeRemainingText.Text = string.Empty;
            }
            else if (snap.BatteryPercent <= _powerService.CriticalThresholdPercent)
            {
                StatusDot.Fill = red;
                PowerStateText.Text = loc.GetString("CriticalBatteryLabel");
                BatteryFill.Background = red;
                TimeRemainingText.Text = FormatRemaining(snap.EstimatedRemaining, loc);
            }
            else
            {
                StatusDot.Fill = gold;
                PowerStateText.Text = loc.GetString("OnBatteryLabel");
                BatteryFill.Background = gold;
                TimeRemainingText.Text = FormatRemaining(snap.EstimatedRemaining, loc);
            }

            double barWidth = Math.Max(0.0, ExpandedWidth - 40.0);
            BatteryFill.Width = barWidth * (Math.Clamp(snap.BatteryPercent, 0, 100) / 100.0);
        }

        PowerCutToggleButton.Content = _powerService.PowerCutAlertEnabled
            ? loc.GetString("EnabledLabel")
            : loc.GetString("DisabledLabel");
        PowerCutToggleButton.BorderBrush = _powerService.PowerCutAlertEnabled
            ? gold
            : (Brush)Application.Current.FindResource("NigatPillInnerHighlightBrush");

        LowThresholdLabel.Text = $"{loc.GetString("WarnAtLabel")} {_powerService.LowThresholdPercent}%";
        CriticalThresholdLabel.Text = $"{loc.GetString("CritAtLabel")} {_powerService.CriticalThresholdPercent}%";
    }

    private static string FormatRemaining(TimeSpan? remaining, LocalizationService loc)
    {
        if (!remaining.HasValue || remaining.Value <= TimeSpan.Zero)
        {
            return loc.GetString("EstimatingTimeLabel");
        }

        int hours = (int)remaining.Value.TotalHours;
        int minutes = remaining.Value.Minutes;
        return hours > 0
            ? $"{hours}h {minutes}m {loc.GetString("LeftLabel")}"
            : $"{minutes}m {loc.GetString("LeftLabel")}";
    }

    private void OnTogglePowerCutAlertClick(object sender, RoutedEventArgs e)
    {
        _powerService.PowerCutAlertEnabled = !_powerService.PowerCutAlertEnabled;
        RefreshDisplay();
        _onSettingsChanged?.Invoke();
    }

    private void OnLowMinusClick(object sender, RoutedEventArgs e)
    {
        _powerService.LowThresholdPercent = Math.Max(_powerService.CriticalThresholdPercent + 5, _powerService.LowThresholdPercent - 5);
        RefreshDisplay();
        _onSettingsChanged?.Invoke();
    }

    private void OnLowPlusClick(object sender, RoutedEventArgs e)
    {
        _powerService.LowThresholdPercent = Math.Min(50, _powerService.LowThresholdPercent + 5);
        RefreshDisplay();
        _onSettingsChanged?.Invoke();
    }

    private void OnCriticalMinusClick(object sender, RoutedEventArgs e)
    {
        _powerService.CriticalThresholdPercent = Math.Max(5, _powerService.CriticalThresholdPercent - 5);
        RefreshDisplay();
        _onSettingsChanged?.Invoke();
    }

    private void OnCriticalPlusClick(object sender, RoutedEventArgs e)
    {
        _powerService.CriticalThresholdPercent = Math.Min(_powerService.LowThresholdPercent - 5, _powerService.CriticalThresholdPercent + 5);
        RefreshDisplay();
        _onSettingsChanged?.Invoke();
    }
}
