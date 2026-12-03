using System.Text.RegularExpressions;

namespace NovaisBoost.Core.Telemetry;

/// <summary>F36.14/F36.15: disk latency, queue, active time and per-process I/O from PDH.</summary>
public static class DiskCounterMetrics
{
    /// <param name="secondsPerTransfer">\PhysicalDisk(_Total)\Avg. Disk sec/Transfer.</param>
    /// <param name="idlePercent">\PhysicalDisk(_Total)\% Idle Time.</param>
    /// <param name="processIo">\Process(*)\IO Data Bytes/sec.</param>
    public static IEnumerable<MetricSample> Samples(double? secondsPerTransfer, double? queueLength, double? idlePercent,
        IReadOnlyList<(string Instance, double Value)> processIo, DateTimeOffset timestamp)
    {
        yield return ExistingMetrics.Number("DK-07", timestamp, secondsPerTransfer * 1000, @"PDH PhysicalDisk(_Total)\Avg. Disk sec/Transfer");
        yield return ExistingMetrics.Number("DK-08", timestamp, queueLength, @"PDH PhysicalDisk(_Total)\Current Disk Queue Length");
        yield return ExistingMetrics.Number("DK-09", timestamp, idlePercent is { } idle ? Math.Clamp(100 - idle, 0, 100) : null,
            @"PDH PhysicalDisk(_Total)\% Idle Time");
        var processes = processIo.Where(item => item.Instance is not ("_Total" or "Idle") && item.Value >= 0).ToArray();
        yield return ExistingMetrics.Number("SY-12", timestamp, processes.Length == 0 ? null : processes.Sum(item => item.Value),
            @"PDH Process(*)\IO Data Bytes/sec");
        foreach (var (name, value) in processes.Where(item => item.Value > 0).OrderByDescending(item => item.Value).Take(3))
            yield return ExistingMetrics.Number("SY-12", timestamp, value, @"PDH Process(*)\IO Data Bytes/sec", name);
    }
}

/// <summary>
/// F36.8: GPU engine load like Task Manager: per physical engine, the sum over processes; per engine type, the busiest engine.
/// Instance names look like "pid_1234_luid_0x0_0x1234_phys_0_eng_0_engtype_3D".
/// </summary>
public static partial class GpuEngineMetrics
{
    public static IEnumerable<MetricSample> Samples(IReadOnlyList<(string Instance, double Value)> engines, DateTimeOffset timestamp)
    {
        var parsed = engines.Select(item => (Match: EngineName().Match(item.Instance), item.Value)).Where(item => item.Match.Success).ToArray();
        if (parsed.Length == 0)
        {
            yield return ExistingMetrics.Number("GP-18", timestamp, null, @"PDH GPU Engine(*)\Utilization Percentage", "3D");
            yield break;
        }
        var byEngine = parsed.GroupBy(item => (Adapter: item.Match.Groups["luid"].Value, Physical: item.Match.Groups["phys"].Value,
                Engine: item.Match.Groups["eng"].Value, Type: item.Match.Groups["type"].Value))
            .Select(group => (group.Key.Type, Load: Math.Min(100, group.Sum(item => item.Value))));
        foreach (var type in byEngine.GroupBy(engine => engine.Type).OrderBy(group => group.Key, StringComparer.Ordinal))
            yield return ExistingMetrics.Number("GP-18", timestamp, type.Max(engine => engine.Load), @"PDH GPU Engine(*)\Utilization Percentage", type.Key);
    }

    [GeneratedRegex(@"luid_(?<luid>0x[0-9a-fA-F]+_0x[0-9a-fA-F]+)_phys_(?<phys>\d+)_eng_(?<eng>\d+)_engtype_(?<type>.+)$")]
    private static partial Regex EngineName();
}
