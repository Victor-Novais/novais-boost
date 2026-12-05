namespace NovaisBoost.Core;

/// <summary>Correlates slow frames with nearby sampled background-process CPU and I/O activity.</summary>
public static class FrameAttribution
{
    public static IReadOnlyList<FrameSpikeAttribution> Match(IReadOnlyList<FrameSample> frames,
        IReadOnlyList<ProcessActivitySample> activity, double thresholdMs, double warmupSeconds = 0,
        double windowSeconds = 0.5)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(thresholdMs);
        ArgumentOutOfRangeException.ThrowIfNegative(warmupSeconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(windowSeconds);

        var result = new List<FrameSpikeAttribution>();
        var offset = warmupSeconds;
        for (var index = 0; index < frames.Count; index++)
        {
            var frame = frames[index];
            offset += Math.Max(0, frame.FrameTimeMs) / 1000d;
            if (!double.IsFinite(frame.FrameTimeMs) || frame.FrameTimeMs <= thresholdMs)
                continue;

            var candidates = activity.Where(sample => Math.Abs(sample.OffsetSeconds - offset) <= windowSeconds &&
                    !string.IsNullOrWhiteSpace(sample.Process) && double.IsFinite(sample.CpuPercent) &&
                    (sample.IoBytesPerSecond is null || double.IsFinite(sample.IoBytesPerSecond.Value) && sample.IoBytesPerSecond >= 0) &&
                    sample.CpuPercent >= 0)
                .Select(sample => (Sample: sample, Score: Score(sample)))
                .Where(item => item.Score > 0)
                .OrderByDescending(item => item.Score)
                .ThenBy(item => Math.Abs(item.Sample.OffsetSeconds - offset))
                .ToArray();
            var likely = candidates.FirstOrDefault().Sample;
            result.Add(new FrameSpikeAttribution(index, offset, frame.FrameTimeMs, likely?.Process,
                likely?.CpuPercent, likely?.IoBytesPerSecond));
        }
        return result;
    }

    private static double Score(ProcessActivitySample sample) =>
        sample.CpuPercent + Math.Min((sample.IoBytesPerSecond ?? 0) / (1024 * 1024d) * 10, 100);
}
