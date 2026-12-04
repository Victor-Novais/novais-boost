namespace NovaisBoost.Core;

/// <param name="OffsetSeconds">Seconds since the network probe started (it starts together with the frame capture).</param>
/// <param name="RttMs">Round trip, or null when the probe got no answer.</param>
public sealed record NetworkProbeSample(double OffsetSeconds, double? RttMs);

/// <summary>
/// F37.5: ping, jitter and loss measured during a frame capture, and how many of its stutters happened within
/// <see cref="CaptureNetwork.AlignmentSeconds"/> of a ping spike. A stutter next to a spike points at the network, not at the PC.
/// </summary>
public sealed record NetworkDuringCapture(int Probes, double AveragePingMs, double JitterMs, double LossPercent, double MaxPingMs,
    int Spikes, int Stutters, int StuttersNearSpike);

public static class CaptureNetwork
{
    /// <summary>A stutter and a spike closer than this are counted as the same event.</summary>
    public const double AlignmentSeconds = 1;

    /// <summary>A reply this far above the median (and at least <see cref="SpikeFloorMs"/> over it) is a spike; a lost probe is one too.</summary>
    public const double SpikeFactor = 2;

    public const double SpikeFloorMs = 30;

    /// <param name="frameOffsetSeconds">Seconds of the capture dropped before the first frame of <paramref name="frames"/> (the warm-up).</param>
    public static NetworkDuringCapture? Summarize(IReadOnlyList<NetworkProbeSample> samples, IReadOnlyList<FrameSample> frames, double stutterThresholdMs,
        double frameOffsetSeconds = 0)
    {
        if (samples.Count < 5)
            return null;
        var replies = samples.Where(sample => sample.RttMs is >= 0).OrderBy(sample => sample.OffsetSeconds).ToArray();
        var stats = NetworkAnalysis.Ping(samples.OrderBy(sample => sample.OffsetSeconds).Select(sample => sample.RttMs).ToArray());
        if (replies.Length == 0)
            return new NetworkDuringCapture(samples.Count, 0, 0, 100, 0, samples.Count, 0, 0);

        var median = FrameAnalysis.Median(replies.Select(sample => sample.RttMs!.Value).Order().ToArray());
        var limit = Math.Max(median * SpikeFactor, median + SpikeFloorMs);
        var spikes = samples.Where(sample => sample.RttMs is not { } rtt || rtt > limit).Select(sample => sample.OffsetSeconds).Order().ToArray();

        var stutters = new List<double>();
        var elapsed = frameOffsetSeconds;
        foreach (var frame in frames.Where(frame => frame.FrameTimeMs > 0 && double.IsFinite(frame.FrameTimeMs)))
        {
            elapsed += frame.FrameTimeMs / 1000;
            if (frame.FrameTimeMs > stutterThresholdMs)
                stutters.Add(elapsed);
        }
        var near = stutters.Count(time => spikes.Any(spike => Math.Abs(spike - time) <= AlignmentSeconds));
        return new NetworkDuringCapture(samples.Count, stats.AverageMs, stats.JitterMs, stats.LossPercent, replies.Max(sample => sample.RttMs!.Value),
            spikes.Length, stutters.Count, near);
    }

    public static IReadOnlyList<Finding> Evaluate(NetworkDuringCapture capture)
    {
        var findings = new List<Finding>();
        if (capture.Stutters >= 3 && capture.StuttersNearSpike * 2 >= capture.Stutters)
            findings.Add(new Finding("stutter-network", Severity.Warning, Strings.T("capture.networkTitle", capture.StuttersNearSpike, capture.Stutters),
                Strings.T("capture.networkDetail", capture.Spikes), Strings.T("capture.networkAdvice"), "ICMP + PresentMon"));
        else if (capture.LossPercent >= 2)
            findings.Add(new Finding("capture-packet-loss", Severity.Warning, Strings.T("capture.lossTitle", capture.LossPercent),
                Strings.T("capture.lossDetail"), Strings.T("capture.networkAdvice"), "ICMP"));
        return findings;
    }
}
