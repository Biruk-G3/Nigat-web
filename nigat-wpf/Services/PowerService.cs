using System;
using System.Runtime.InteropServices;

namespace Nigat.Services;

public enum PowerAlertKind
{
    PowerCut,
    LowBatteryWarning,
    CriticalBatteryAlert
}

public sealed record PowerSnapshot(
    bool HasBattery,
    bool IsOnAcPower,
    bool IsCharging,
    int BatteryPercent,
    TimeSpan? EstimatedRemaining);

public sealed record PowerAlertEventArgs(PowerAlertKind Kind, int BatteryPercent);

/// <summary>
/// Monitors Windows AC/battery status via GetSystemPowerStatus and triggers
/// power-cut and configurable low/critical battery alerts (defaults: 20% and 10%).
/// </summary>
public sealed class PowerService
{
    private bool? _lastKnownAcPower;
    private bool _lowAlertSentThisDischarge;
    private bool _criticalAlertSentThisDischarge;

    public bool PowerCutAlertEnabled { get; set; } = true;
    public int LowThresholdPercent { get; set; } = 20;
    public int CriticalThresholdPercent { get; set; } = 10;

    public PowerSnapshot Current { get; private set; } = ReadSystemPowerSnapshot();

    public event Action<PowerSnapshot>? SnapshotChanged;
    public event Action<PowerAlertEventArgs>? AlertTriggered;

    public void RefreshFromSystem()
    {
        PowerSnapshot snapshot = ReadSystemPowerSnapshot();
        EvaluateSnapshot(snapshot);
    }

    /// <summary>
    /// Evaluates a PowerSnapshot against previous state and thresholds.
    /// Exposed directly so power-cut and threshold transitions are deterministically unit-testable.
    /// </summary>
    public void EvaluateSnapshot(PowerSnapshot snapshot)
    {
        bool? previousAc = _lastKnownAcPower;
        _lastKnownAcPower = snapshot.IsOnAcPower;
        Current = snapshot;

        SnapshotChanged?.Invoke(snapshot);

        if (!snapshot.HasBattery)
        {
            return;
        }

        if (snapshot.IsOnAcPower)
        {
            // Reset per-discharge alert latches when AC power returns.
            _lowAlertSentThisDischarge = false;
            _criticalAlertSentThisDischarge = false;
            return;
        }

        // 1. Detect AC -> Battery power-cut transition.
        if (PowerCutAlertEnabled && previousAc == true && !snapshot.IsOnAcPower)
        {
            AlertTriggered?.Invoke(new PowerAlertEventArgs(PowerAlertKind.PowerCut, snapshot.BatteryPercent));
        }

        // 2. Check critical threshold first (default 10%), then low threshold (default 20%).
        if (snapshot.BatteryPercent <= CriticalThresholdPercent && !_criticalAlertSentThisDischarge)
        {
            _criticalAlertSentThisDischarge = true;
            _lowAlertSentThisDischarge = true;
            AlertTriggered?.Invoke(new PowerAlertEventArgs(PowerAlertKind.CriticalBatteryAlert, snapshot.BatteryPercent));
        }
        else if (snapshot.BatteryPercent <= LowThresholdPercent && !_lowAlertSentThisDischarge)
        {
            _lowAlertSentThisDischarge = true;
            AlertTriggered?.Invoke(new PowerAlertEventArgs(PowerAlertKind.LowBatteryWarning, snapshot.BatteryPercent));
        }
    }

    public static PowerSnapshot ReadSystemPowerSnapshot()
    {
        if (!GetSystemPowerStatus(out SYSTEM_POWER_STATUS status))
        {
            return new PowerSnapshot(false, true, false, 100, null);
        }

        bool hasBattery = status.BatteryFlag != 128 && status.BatteryLifePercent <= 100;
        bool isOnAc = status.ACLineStatus != 0;
        bool isCharging = (status.BatteryFlag & 8) != 0;
        int percent = status.BatteryLifePercent <= 100 ? status.BatteryLifePercent : 100;

        TimeSpan? remaining = status.BatteryLifeTime > 0 && !isOnAc
            ? TimeSpan.FromSeconds(status.BatteryLifeTime)
            : null;

        return new PowerSnapshot(hasBattery, isOnAc, isCharging, percent, remaining);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SYSTEM_POWER_STATUS
    {
        public byte ACLineStatus;
        public byte BatteryFlag;
        public byte BatteryLifePercent;
        public byte SystemStatusFlag;
        public int BatteryLifeTime;
        public int BatteryFullLifeTime;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS lpSystemPowerStatus);
}
