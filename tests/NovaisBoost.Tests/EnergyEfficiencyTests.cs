using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class EnergyEfficiencyTests
{
    [Fact]
    public void FpsPerWattUsesMeanMeasuredSystemDischarge()
    {
        var readings = new BatteryPowerSample[]
        {
            new(1, Reading(PowerSource.Battery, 40)),
            new(2, Reading(PowerSource.Battery, 50))
        };

        Assert.Equal(4, EnergyEfficiencyAnalysis.FpsPerWatt(180, readings));
        Assert.Null(EnergyEfficiencyAnalysis.FpsPerWatt(180, [new(1, Reading(PowerSource.Battery, 40))]));
        Assert.Equal(4, EnergyEfficiencyAnalysis.FpsPerWatt(180,
            [new(0.5, Reading(PowerSource.Ac, 100)), .. readings], warmupSeconds: 1));
    }

    [Theory]
    [InlineData(PowerSource.Ac, 40)]
    [InlineData(PowerSource.Unknown, 40)]
    [InlineData(PowerSource.Battery, 0)]
    [InlineData(PowerSource.Battery, -1)]
    public void FpsPerWattIsUnavailableWithoutPositiveBatteryDischarge(PowerSource source, double watts)
    {
        Assert.Null(EnergyEfficiencyAnalysis.FpsPerWatt(180, [new(1, Reading(source, watts)), new(2, Reading(source, watts))]));
        Assert.Null(EnergyEfficiencyAnalysis.FpsPerWatt(180, Reading(source, watts)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void FpsPerWattRejectsInvalidFrameRates(double fps) =>
        Assert.Null(EnergyEfficiencyAnalysis.FpsPerWatt(fps,
            [new(1, Reading(PowerSource.Battery, 40)), new(2, Reading(PowerSource.Battery, 40))]));

    [Fact]
    public void FpsPerWattRejectsGapsOrPowerSourceChangesDuringCapture()
    {
        Assert.Null(EnergyEfficiencyAnalysis.FpsPerWatt(180,
            [new(1, Reading(PowerSource.Battery, 40)), new(2, null)]));
        Assert.Null(EnergyEfficiencyAnalysis.FpsPerWatt(180,
            [new(1, Reading(PowerSource.Battery, 40)), new(2, Reading(PowerSource.Ac, 40))]));
    }

    private static BatteryTelemetryReading Reading(PowerSource source, double watts) =>
        new(source, 70, watts, 60, "fixture");
}
