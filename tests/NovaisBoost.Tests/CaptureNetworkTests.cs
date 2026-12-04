using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Tests;

public sealed class CaptureNetworkTests
{
    private static NetworkProbeSample[] Probes(Func<int, double?> reply, int count = 120) =>
        Enumerable.Range(0, count).Select(index => new NetworkProbeSample(index * 0.5, reply(index))).ToArray();

    /// <summary>10 s of 100 FPS with one 80 ms frame at second <paramref name="at"/> (after the offset).</summary>
    private static List<FrameSample> Frames(params double[] stutterSeconds)
    {
        var frames = new List<FrameSample>();
        var elapsed = 0d;
        var pending = stutterSeconds.Order().ToList();
        while (elapsed < 50)
        {
            var time = pending.Count > 0 && elapsed >= pending[0] ? 80d : 10d;
            if (time == 80)
                pending.RemoveAt(0);
            frames.Add(new FrameSample(time));
            elapsed += time / 1000;
        }
        return frames;
    }

    [Fact]
    public void StuttersNextToPingSpikesAreCountedAndTheWarmupShiftsTheFrameClock()
    {
        // Spikes at 20.0 s and 40.0 s of the capture (probe index 40 and 80). Frames start after 10 s of warm-up.
        var samples = Probes(index => index is 40 or 80 ? 250 : 20);
        var frames = Frames(10.2, 30.2, 35);
        var summary = CaptureNetwork.Summarize(samples, frames, 40, frameOffsetSeconds: 10)!;
        Assert.Equal(3, summary.Stutters);
        Assert.Equal(2, summary.Spikes);
        Assert.Equal(2, summary.StuttersNearSpike);
        Assert.Equal(250, summary.MaxPingMs);
        Assert.Equal(0, summary.LossPercent);

        var withoutOffset = CaptureNetwork.Summarize(samples, frames, 40)!;
        Assert.NotEqual(summary.StuttersNearSpike, withoutOffset.StuttersNearSpike);
    }

    [Fact]
    public void LostProbesCountAsSpikesAndAllLostMeansTotalLoss()
    {
        var lossy = CaptureNetwork.Summarize(Probes(index => index % 10 == 0 ? null : 15), Frames(), 40)!;
        Assert.Equal(10, lossy.LossPercent);
        Assert.Equal(12, lossy.Spikes);

        var dead = CaptureNetwork.Summarize(Probes(_ => null), Frames(), 40)!;
        Assert.Equal((100, 0), (dead.LossPercent, dead.AveragePingMs));
        Assert.Equal(dead.Probes, dead.Spikes);

        Assert.Null(CaptureNetwork.Summarize(Probes(_ => 20, count: 4), Frames(), 40));
    }

    [Fact]
    public void SmallVariationIsNotASpike()
    {
        var calm = CaptureNetwork.Summarize(Probes(index => 20 + index % 3 * 5), Frames(10, 20, 30), 40)!;
        Assert.Equal(0, calm.Spikes);
        Assert.Equal(0, calm.StuttersNearSpike);
        Assert.Empty(CaptureNetwork.Evaluate(calm));
    }

    [Fact]
    public void FindingsBlameTheNetworkOnlyWhenMostStuttersMatchOrLossIsHigh()
    {
        Assert.Equal("stutter-network", Assert.Single(CaptureNetwork.Evaluate(new NetworkDuringCapture(100, 20, 3, 0, 300, 5, 6, 3))).Id);
        Assert.Empty(CaptureNetwork.Evaluate(new NetworkDuringCapture(100, 20, 3, 0, 300, 5, 6, 2)));
        Assert.Empty(CaptureNetwork.Evaluate(new NetworkDuringCapture(100, 20, 3, 0, 300, 5, 2, 2)));
        Assert.Equal("capture-packet-loss", Assert.Single(CaptureNetwork.Evaluate(new NetworkDuringCapture(100, 20, 3, 4, 300, 5, 0, 0))).Id);
    }

    [Fact]
    public void CaptureMetricsAreTaggedWithTheCaptureDimension()
    {
        var samples = ExistingMetrics.CaptureNetwork(new NetworkDuringCapture(100, 22, 3, 1, 90, 2, 0, 0), DateTimeOffset.UnixEpoch).ToArray();
        Assert.Equal(["NW-01", "NW-02", "NW-03"], samples.Select(sample => sample.MetricId));
        Assert.All(samples, sample => Assert.Equal("capture", sample.Dimension));
        Assert.Equal(22, samples[0].Value);
        var dead = ExistingMetrics.CaptureNetwork(new NetworkDuringCapture(100, 0, 0, 100, 0, 100, 0, 0), DateTimeOffset.UnixEpoch).First();
        Assert.Equal(MetricQuality.Unavailable, dead.Quality);
    }
}
