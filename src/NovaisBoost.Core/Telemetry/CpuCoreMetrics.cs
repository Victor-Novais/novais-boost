using System.Globalization;

namespace NovaisBoost.Core.Telemetry;

/// <summary>One collection of the "Processor Information(*)" counters. Instance names are "group,index" or "_Total".</summary>
public sealed record CpuCounterSnapshot(
    IReadOnlyList<(string Instance, double Value)> Utility,
    IReadOnlyList<(string Instance, double Value)> Performance,
    IReadOnlyList<(string Instance, double Value)> Frequency,
    IReadOnlyList<(string Instance, double Value)> C1,
    IReadOnlyList<(string Instance, double Value)> C2,
    IReadOnlyList<(string Instance, double Value)> C3,
    double? PerformanceLimit);

/// <summary>F36.1: per-core load and clocks, P-core × E-core load, throttling and C-state residency from PDH.</summary>
public static class CpuCoreMetrics
{
    private const string Source = "PDH Processor Information(*)";

    /// <summary>Below this "% Performance Limit" the CPU is being held back (thermal, power or current limit).</summary>
    public const double ThrottledBelowPercent = 99;

    public static IEnumerable<MetricSample> Samples(CpuCounterSnapshot counters, CpuTopology? topology, DateTimeOffset timestamp)
    {
        var cores = counters.Utility.Where(item => IsCore(item.Instance)).ToArray();
        foreach (var (instance, value) in cores)
            yield return ExistingMetrics.Number("CP-02", timestamp, value, Source + @"\% Processor Utility", instance);

        var performance = counters.Performance.ToDictionary(item => item.Instance, item => item.Value, StringComparer.Ordinal);
        foreach (var (instance, mhz) in counters.Frequency.Where(item => IsCore(item.Instance)))
            if (performance.TryGetValue(instance, out var percent))
                yield return ExistingMetrics.Number("CP-07", timestamp, mhz * percent / 100,
                    Source + @"\Processor Frequency × % Processor Performance", instance);
        var totalFrequency = Total(counters.Frequency);
        var totalPerformance = Total(counters.Performance);
        yield return ExistingMetrics.Number("CP-06", timestamp, totalFrequency * totalPerformance / 100,
            @"PDH Processor Information(_Total)\Processor Frequency × % Processor Performance");

        yield return ExistingMetrics.Number("CP-11", timestamp, counters.PerformanceLimit is { } limit ? limit < ThrottledBelowPercent ? 1 : 0 : null,
            @"PDH Processor Information(_Total)\% Performance Limit");
        foreach (var (state, values) in new[] { ("C1", counters.C1), ("C2", counters.C2), ("C3", counters.C3) })
            yield return ExistingMetrics.Number("CP-14", timestamp, Total(values), $@"PDH Processor Information(_Total)\% {state} Time", state);

        var (performanceCores, efficiencyCores) = Split(cores, topology);
        yield return ExistingMetrics.Number("CP-04", timestamp, Average(performanceCores), Source + " + GetSystemCpuSetInformation (EfficiencyClass)");
        yield return ExistingMetrics.Number("CP-05", timestamp, Average(efficiencyCores), Source + " + GetSystemCpuSetInformation (EfficiencyClass)");
    }

    /// <summary>
    /// Hybrid CPUs: the highest EfficiencyClass is a P-core and the lowest an E-core. Other CPUs have only P-cores, so the
    /// E-core list is empty and CP-05 stays unavailable.
    /// </summary>
    public static (double[] Performance, double[] Efficiency) Split(IReadOnlyList<(string Instance, double Value)> cores, CpuTopology? topology)
    {
        if (topology is not { IsHybrid: true })
            return (cores.Select(core => core.Value).ToArray(), []);
        var fastest = topology.Sets.Max(set => set.EfficiencyClass);
        var slowest = topology.Sets.Min(set => set.EfficiencyClass);
        var classes = topology.Sets.ToDictionary(set => (set.Group, set.LogicalProcessorIndex), set => set.EfficiencyClass);
        var performance = new List<double>();
        var efficiency = new List<double>();
        foreach (var (instance, value) in cores)
        {
            if (Parse(instance) is not { } key || !classes.TryGetValue(key, out var efficiencyClass))
                continue;
            if (efficiencyClass == fastest)
                performance.Add(value);
            else if (efficiencyClass == slowest)
                efficiency.Add(value);
        }
        return (performance.ToArray(), efficiency.ToArray());
    }

    private static bool IsCore(string instance) => !instance.Contains("_Total", StringComparison.OrdinalIgnoreCase) && Parse(instance) is not null;

    private static (ushort Group, byte Index)? Parse(string instance)
    {
        var parts = instance.Split(',');
        return parts.Length == 2 && ushort.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var group) &&
            byte.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var index) ? (group, index) : null;
    }

    private static double? Total(IReadOnlyList<(string Instance, double Value)> values) =>
        values.Where(item => item.Instance == "_Total").Select(item => (double?)item.Value).FirstOrDefault();

    private static double? Average(double[] values) => values.Length == 0 ? null : values.Average();
}
