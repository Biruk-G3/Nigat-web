using System;
using System.Collections.Generic;
using Nigat.Services;
using Xunit;

namespace Nigat.Tests;

public class PowerServiceTests
{
    [Fact]
    public void PowerCutAlert_FiresOnceWhenTransitioningFromAcToBattery()
    {
        var power = new PowerService();
        var alerts = new List<PowerAlertEventArgs>();
        power.AlertTriggered += a => alerts.Add(a);

        // Initial AC baseline
        power.EvaluateSnapshot(new PowerSnapshot(true, IsOnAcPower: true, IsCharging: true, BatteryPercent: 85, null));
        Assert.Empty(alerts);

        // Power cut: AC -> Battery
        power.EvaluateSnapshot(new PowerSnapshot(true, IsOnAcPower: false, IsCharging: false, BatteryPercent: 84, TimeSpan.FromHours(3)));
        Assert.Single(alerts);
        Assert.Equal(PowerAlertKind.PowerCut, alerts[0].Kind);
        Assert.Equal(84, alerts[0].BatteryPercent);

        // Staying on battery should not re-trigger PowerCut
        power.EvaluateSnapshot(new PowerSnapshot(true, IsOnAcPower: false, IsCharging: false, BatteryPercent: 80, TimeSpan.FromHours(2.8)));
        Assert.Single(alerts);
    }

    [Fact]
    public void LowAndCriticalAlerts_LatchOncePerDischarge_AndResetOnAcRestore()
    {
        var power = new PowerService
        {
            PowerCutAlertEnabled = false,
            LowThresholdPercent = 20,
            CriticalThresholdPercent = 10
        };
        var alerts = new List<PowerAlertEventArgs>();
        power.AlertTriggered += a => alerts.Add(a);

        power.EvaluateSnapshot(new PowerSnapshot(true, false, false, 25, TimeSpan.FromMinutes(50)));
        Assert.Empty(alerts);

        // Hits 20% -> Low warning once
        power.EvaluateSnapshot(new PowerSnapshot(true, false, false, 20, TimeSpan.FromMinutes(38)));
        power.EvaluateSnapshot(new PowerSnapshot(true, false, false, 18, TimeSpan.FromMinutes(34)));
        Assert.Single(alerts);
        Assert.Equal(PowerAlertKind.LowBatteryWarning, alerts[0].Kind);

        // Hits 10% -> Critical alert once
        power.EvaluateSnapshot(new PowerSnapshot(true, false, false, 10, TimeSpan.FromMinutes(15)));
        power.EvaluateSnapshot(new PowerSnapshot(true, false, false, 7, TimeSpan.FromMinutes(10)));
        Assert.Equal(2, alerts.Count);
        Assert.Equal(PowerAlertKind.CriticalBatteryAlert, alerts[1].Kind);

        // AC returns -> latches reset so next discharge alerts again
        power.EvaluateSnapshot(new PowerSnapshot(true, true, true, 12, null));
        power.EvaluateSnapshot(new PowerSnapshot(true, false, false, 19, TimeSpan.FromMinutes(35)));
        Assert.Equal(3, alerts.Count);
        Assert.Equal(PowerAlertKind.LowBatteryWarning, alerts[2].Kind);
    }

    [Fact]
    public void DesktopWithoutBattery_NeverEmitsPowerCutOrBatteryAlerts()
    {
        var power = new PowerService();
        var alerts = new List<PowerAlertEventArgs>();
        power.AlertTriggered += a => alerts.Add(a);

        power.EvaluateSnapshot(new PowerSnapshot(HasBattery: false, IsOnAcPower: true, IsCharging: false, BatteryPercent: 100, null));
        power.EvaluateSnapshot(new PowerSnapshot(HasBattery: false, IsOnAcPower: false, IsCharging: false, BatteryPercent: 5, null));

        Assert.Empty(alerts);
    }
}
