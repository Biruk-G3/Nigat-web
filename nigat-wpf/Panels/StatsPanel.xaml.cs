using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Nigat.Services;

namespace Nigat.Panels;

public partial class StatsPanel : UserControl, IPanel
{
    private const double CardBarTrackWidth = 172.0;

    private readonly SystemStatsService _statsService;
    private readonly PowerService? _powerService;
    private readonly DispatcherTimer _timer;

    public string Id => "stats";
    public string TitleKey => "NavStats";
    public Geometry IconGeometry { get; } = Geometry.Parse("M2 12h4v8H2zM10 4h4v16h-4zM18 8h4v12h-4z");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 370.0;
    public UIElement View => this;

    public StatsPanel(SystemStatsService statsService, PowerService? powerService = null)
    {
        _statsService = statsService;
        _powerService = powerService;
        InitializeComponent();

        HostInfoText.Text = $"{Environment.MachineName} · {Environment.ProcessorCount} cores";
        CpuCoresText.Text = $"{Environment.ProcessorCount} logical processors";
        RefreshDisplay();

        _timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(1.5)
        };
        _timer.Tick += (_, _) => RefreshDisplay();
    }

    public void OnActivated()
    {
        RefreshDisplay();
        _timer.Start();
    }

    public void OnDeactivated()
    {
        _timer.Stop();
    }

    public void RefreshLocalization()
    {
    }

    public void RefreshDisplay()
    {
        SystemStatsSnapshot snap = _statsService.Refresh();
        CpuText.Text = $"{snap.CpuUsagePercent}%";
        CpuBarFill.Width = CardBarTrackWidth * (Math.Clamp(snap.CpuUsagePercent, 0, 100) / 100.0);

        RamText.Text = $"{snap.RamUsedGb} GB";
        RamDetailText.Text = $"{snap.RamUsedGb} GB / {snap.RamTotalGb} GB";
        double ramRatio = snap.RamTotalGb > 0 ? Math.Clamp((double)snap.RamUsedGb / snap.RamTotalGb, 0.0, 1.0) : 0.0;
        RamBarFill.Width = CardBarTrackWidth * ramRatio;

        DiskText.Text = $"{snap.DiskFreeGb} GB";
        DiskDetailText.Text = $"{snap.DiskFreeGb} GB free of {snap.DiskTotalGb} GB";
        double usedDiskRatio = snap.DiskTotalGb > 0 ? Math.Clamp((double)(snap.DiskTotalGb - snap.DiskFreeGb) / snap.DiskTotalGb, 0.0, 1.0) : 0.0;
        DiskBarFill.Width = CardBarTrackWidth * usedDiskRatio;

        NetDownText.Text = FormatKbps(snap.NetworkDownKbps);
        NetUpText.Text = FormatKbps(snap.NetworkUpKbps);

        if (_powerService is not null)
        {
            PowerSnapshot p = _powerService.Current;
            BatteryPercentText.Text = p.HasBattery ? $"{p.BatteryPercent}%" : "AC Power";
            BatteryStateText.Text = !p.HasBattery
                ? "Desktop / Direct AC"
                : p.IsCharging ? "Charging" : (p.IsOnAcPower ? "Plugged in" : "On Battery");
        }
        else
        {
            BatteryPercentText.Text = "AC / Ready";
            BatteryStateText.Text = "Monitoring";
        }
    }

    private static string FormatKbps(double kbps)
    {
        if (kbps >= 1024.0)
        {
            return $"{kbps / 1024.0:F1} MB/s";
        }
        return $"{kbps:F1} KB/s";
    }
}
