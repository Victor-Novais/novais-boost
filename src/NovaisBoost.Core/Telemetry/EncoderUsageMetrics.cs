using System.Text.RegularExpressions;

namespace NovaisBoost.Core.Telemetry;

public sealed record EncoderUsageReading(string Adapter, double Percent, string Source);

/// <summary>Normalizes exact encoder utilization readings without substituting whole-GPU activity.</summary>
public static partial class EncoderUsageMetrics
{
    private const string PdhSource = @"PDH \GPU Engine(*)\Utilization Percentage (engtype_VideoEncode)";

    /// <summary>Combines process instances for each physical VideoEncode engine and preserves separate GPU engines.</summary>
    public static IReadOnlyList<EncoderUsageReading> FromPdh(IReadOnlyList<(string Instance, double Value)> counters)
    {
        var parsed = counters
            .Where(item => double.IsFinite(item.Value) && item.Value is >= 0 and <= 100)
            .Select(item => (Match: EngineName().Match(item.Instance), item.Value))
            .Where(item => item.Match.Success && item.Match.Groups["type"].Value.Equals("VideoEncode", StringComparison.OrdinalIgnoreCase))
            .GroupBy(item => (Adapter: item.Match.Groups["luid"].Value, Physical: item.Match.Groups["phys"].Value,
                Engine: item.Match.Groups["eng"].Value))
            .OrderBy(group => group.Key.Adapter, StringComparer.Ordinal)
            .ThenBy(group => group.Key.Physical, StringComparer.Ordinal)
            .ThenBy(group => group.Key.Engine, StringComparer.Ordinal);

        return parsed.Select(group => new EncoderUsageReading(
            $"{group.Key.Adapter}/phys_{group.Key.Physical}/eng_{group.Key.Engine}",
            Math.Clamp(group.Sum(item => item.Value), 0, 100), PdhSource)).ToArray();
    }

    /// <summary>Returns measured samples from supported readers; invalid or absent readings remain unavailable.</summary>
    public static IEnumerable<MetricSample> Samples(IEnumerable<EncoderUsageReading> readings, DateTimeOffset timestamp)
    {
        var valid = readings.Where(reading => !string.IsNullOrWhiteSpace(reading.Adapter) &&
            !string.IsNullOrWhiteSpace(reading.Source) && double.IsFinite(reading.Percent) && reading.Percent is >= 0 and <= 100).ToArray();
        foreach (var reading in valid)
            yield return ExistingMetrics.Number("ST-01", timestamp, reading.Percent, reading.Source, reading.Adapter);

        if (valid.Length == 0)
            yield return ExistingMetrics.Number("ST-01", timestamp, null,
                "NVML/PDH VideoEncode counters; no supported encoder reading is available");
    }

    [GeneratedRegex(@"luid_(?<luid>0x[0-9a-fA-F]+_0x[0-9a-fA-F]+)_phys_(?<phys>\d+)_eng_(?<eng>\d+)_engtype_(?<type>.+)$")]
    private static partial Regex EngineName();
}
