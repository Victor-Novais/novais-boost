namespace NovaisBoost.Core;

public sealed record BatteryPowerSample(double OffsetSeconds, BatteryTelemetryReading? Reading);

/// <summary>Computes FPS per watt only from a measured system battery discharge rate.</summary>
public static class EnergyEfficiencyAnalysis
{
    public static double? FpsPerWatt(double? fps, IReadOnlyList<BatteryPowerSample> samples, double warmupSeconds = 0)
    {
        ArgumentNullException.ThrowIfNull(samples);
        if (!double.IsFinite(warmupSeconds) || warmupSeconds < 0)
            return null;
        if (fps is not > 0 || !double.IsFinite(fps.Value) ||
            samples.Any(sample => !double.IsFinite(sample.OffsetSeconds) || sample.OffsetSeconds < 0))
            return null;

        var readings = samples.Where(sample => sample.OffsetSeconds >= warmupSeconds)
            .Select(sample => sample.Reading).ToArray();
        if (readings.Length < 2)
            return null;
        var watts = new double[readings.Length];
        for (var index = 0; index < readings.Length; index++)
        {
            if (readings[index] is not { PowerSource: PowerSource.Battery, DischargeWatts: > 0 } reading ||
                !double.IsFinite(reading.DischargeWatts.Value))
                return null;
            watts[index] = reading.DischargeWatts.Value;
        }

        var averageWatts = watts.Average();
        var result = fps.Value / averageWatts;
        return double.IsFinite(result) && result > 0 ? result : null;
    }

    public static double? FpsPerWatt(double? fps, BatteryTelemetryReading? reading) =>
        fps is > 0 and var value && double.IsFinite(value) && reading is
            { PowerSource: PowerSource.Battery, DischargeWatts: > 0 } battery && double.IsFinite(battery.DischargeWatts.Value)
            ? value / battery.DischargeWatts.Value
            : null;
}
