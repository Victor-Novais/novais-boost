using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Tests;

public sealed class ObsWebSocketMetricsTests
{
    [Fact]
    public void MapsRenderAndAggregateOutputCountersWithoutNetworkAttribution()
    {
        var timestamp = DateTimeOffset.UnixEpoch.AddDays(20_000);

        var samples = ObsWebSocketMetrics.Samples(new ObsWebSocketStats(4, 9), timestamp).ToArray();

        Assert.Equal(2, samples.Length);
        Assert.All(samples, sample => Assert.Equal("ST-02", sample.MetricId));
        Assert.Equal(["render", "output-aggregate"], samples.Select(sample => sample.Dimension));
        Assert.Equal([4d, 9d], samples.Select(sample => sample.Value));
        Assert.Contains("encoder/rede agregados", samples[1].Source, StringComparison.Ordinal);
    }

    [Fact]
    public void MissingStatsDoNotProduceSamples()
    {
        Assert.Empty(ObsWebSocketMetrics.Samples(null, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void RejectsInvalidCountersIndividually()
    {
        var samples = ObsWebSocketMetrics.Samples(new ObsWebSocketStats(-1, double.NaN), DateTimeOffset.UtcNow);

        Assert.Empty(samples);
    }
}
