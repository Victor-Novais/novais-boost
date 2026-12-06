using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Tests;

public sealed class ObsCaptureCostTests
{
    private static FrameStats Round(double fps, double low, double p99 = 10) =>
        new(10_000, 50, fps, low, low * 0.8, 1000 / fps, p99, 0);

    [Fact]
    public void UsesBenchmarkSessionBootstrapAndReportsTheOnePercentLowCost()
    {
        FrameStats[] stopped = [Round(200, 120), Round(202, 121), Round(198, 119)];
        FrameStats[] recording = [Round(190, 110), Round(192, 111), Round(188, 109)];

        var result = ObsCaptureCostAnalysis.Evaluate(stopped, recording, seed: 42);

        Assert.Equal(3, result.Comparison[BenchmarkMetric.OnePercentLowFps].Before.Count);
        Assert.Equal(-result.Comparison[BenchmarkMetric.OnePercentLowFps].CiHighPercent, result.CiLowCostPercent);
        Assert.Equal(-result.Comparison[BenchmarkMetric.OnePercentLowFps].CiLowPercent, result.CiHighCostPercent);
        Assert.InRange(result.CostPercent, 8, 9);
        Assert.True(result.CiLowCostPercent > 0);
        Assert.Equal(Verdict.Worse, result.CostVerdict);
    }

    [Fact]
    public void DoesNotClaimCostWhenTheConfidenceIntervalIncludesZero()
    {
        FrameStats[] stopped = [Round(200, 120), Round(200, 120), Round(200, 120)];
        FrameStats[] recording = [Round(200, 120), Round(200, 120), Round(200, 120)];

        var result = ObsCaptureCostAnalysis.Evaluate(stopped, recording, seed: 1);

        Assert.Equal(0, result.CostPercent);
        Assert.Equal(0, result.CiLowCostPercent);
        Assert.Equal(0, result.CiHighCostPercent);
        Assert.Equal(Verdict.WithinNoise, result.CostVerdict);
    }

    [Fact]
    public void PublishesOnlyARealCaptureAsMeasuredTelemetry()
    {
        var result = ObsCaptureCostAnalysis.Evaluate(
            [Round(200, 120), Round(202, 121), Round(198, 119)],
            [Round(190, 110), Round(192, 111), Round(188, 109)], seed: 42);

        var sample = ObsCaptureCostAnalysis.Sample(result, DateTimeOffset.UnixEpoch);

        Assert.Equal("ST-03", sample.MetricId);
        Assert.Equal(MetricQuality.Measured, sample.Quality);
        Assert.Equal(result.CostPercent, sample.Value);
    }
}
