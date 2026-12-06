using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Tests;

public sealed class GainIndexTests
{
    private static FrameStats Stats(double fps, double low, double? latency) =>
        new(10_000, 50, fps, low, low * 0.8, 1000 / fps, 11, 0, AveragePcLatencyMs: latency);

    private static GainIndexRound Round(double beforeFps, double afterFps, double beforeLow, double afterLow,
        double? beforeLatency, double? afterLatency) =>
        new(Stats(beforeFps, beforeLow, beforeLatency), Stats(afterFps, afterLow, afterLatency));

    [Fact]
    public void ComputesGeometricMeanOfAverageFpsOnePercentLowAndInversePcLatency()
    {
        var round = Round(100, 110, 50, 60, 20, 25);

        var result = GainIndexAnalysis.Evaluate([round, round, round], seed: 42);

        var expected = Math.Pow(1.1 * 1.2 * 0.8, 1d / 3);
        Assert.Equal(expected, result.Index, 12);
        Assert.Equal((expected - 1) * 100, result.ChangePercent, 10);
        Assert.Equal(result.ChangePercent, result.CiLowPercent, 10);
        Assert.Equal(result.ChangePercent, result.CiHighPercent, 10);
        Assert.Equal(Verdict.RealGain, result.Verdict);
        Assert.Equal(3, result.RoundIndices.Count);
        Assert.All(result.RoundIndices, value => Assert.Equal(expected, value, 12));

        var sample = GainIndexAnalysis.Sample(result, DateTimeOffset.UnixEpoch);
        Assert.Equal("GN-01", sample.MetricId);
        Assert.Equal(MetricQuality.Measured, sample.Quality);
        Assert.Equal(expected, sample.Value);
    }

    [Fact]
    public void BootstrapIsDeterministicAndResamplesMatchedRounds()
    {
        GainIndexRound[] rounds =
        [
            Round(100, 108, 50, 54, 20, 18),
            Round(200, 210, 100, 105, 16, 15),
            Round(120, 132, 60, 63, 18, 15),
            Round(160, 176, 80, 84, 25, 20)
        ];

        var first = GainIndexAnalysis.Evaluate(rounds, seed: 117);
        var second = GainIndexAnalysis.Evaluate(rounds, seed: 117);

        Assert.Equal(first.Index, second.Index);
        Assert.Equal(first.ChangePercent, second.ChangePercent);
        Assert.Equal(first.CiLowPercent, second.CiLowPercent);
        Assert.Equal(first.CiHighPercent, second.CiHighPercent);
        Assert.Equal(first.RoundIndices, second.RoundIndices);
        Assert.Equal(rounds.Length, first.RoundIndices.Count);
        Assert.InRange(first.CiLowPercent, -100, first.ChangePercent);
        Assert.InRange(first.CiHighPercent, first.ChangePercent, 1_000);
        Assert.Equal(Verdict.RealGain, first.Verdict);
    }

    [Fact]
    public void ConfidenceIntervalCrossingZeroIsWithinNoiseAndConsistentLossIsWorse()
    {
        var noisy = GainIndexAnalysis.Evaluate(
        [
            Round(100, 120, 50, 60, 20, 20),
            Round(100, 80, 50, 40, 20, 20),
            Round(100, 100, 50, 50, 20, 20)
        ], seed: 12);
        var loss = Round(100, 80, 50, 40, 20, 25);
        var worse = GainIndexAnalysis.Evaluate([loss, loss, loss], seed: 12);

        Assert.True(noisy.CiLowPercent <= 0 && noisy.CiHighPercent >= 0);
        Assert.Equal(Verdict.WithinNoise, noisy.Verdict);
        Assert.True(worse.CiHighPercent < 0);
        Assert.Equal(Verdict.Worse, worse.Verdict);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(6)]
    public void RequiresThreeToFiveMatchedRounds(int count)
    {
        var rounds = Enumerable.Repeat(Round(100, 105, 50, 52, 20, 19), count).ToArray();

        Assert.Throws<ArgumentException>(() => GainIndexAnalysis.Evaluate(rounds, seed: 1));
    }

    [Fact]
    public void RejectsMissingZeroAndInfiniteRequiredValues()
    {
        var good = Round(100, 105, 50, 52, 20, 19);
        var noLatency = Round(100, 105, 50, 52, null, 19);
        var zeroFps = Round(0, 105, 50, 52, 20, 19);
        var infiniteLatency = Round(100, 105, 50, 52, 20, double.PositiveInfinity);

        Assert.Throws<ArgumentException>(() => GainIndexAnalysis.Evaluate([good, good, noLatency], seed: 1));
        Assert.Throws<ArgumentException>(() => GainIndexAnalysis.Evaluate([good, zeroFps, good], seed: 1));
        Assert.Throws<ArgumentException>(() => GainIndexAnalysis.Evaluate([good, good, infiniteLatency], seed: 1));
    }

    [Fact]
    public void CoefficientOfVariationAtThreePercentIsStableAndPublishesMeasuredGn02()
    {
        var result = GainIndexAnalysis.Evaluate(
        [
            Round(100, 97, 50, 48.5, 20, 20 / 0.97),
            Round(100, 100, 50, 50, 20, 20),
            Round(100, 103, 50, 51.5, 20, 20 / 1.03)
        ], seed: 1);

        Assert.Equal(3, result.CoefficientOfVariationPercent, 8);
        Assert.False(result.IsUnstable);
        var sample = GainIndexAnalysis.StabilitySample(result, DateTimeOffset.UnixEpoch);
        Assert.Equal("GN-02", sample.MetricId);
        Assert.Equal(MetricQuality.Measured, sample.Quality);
        Assert.Equal(3, sample.Value.GetValueOrDefault(), 8);
    }

    [Fact]
    public void CoefficientOfVariationAboveThreePercentRequiresRepeatingTheMeasurement()
    {
        var result = GainIndexAnalysis.Evaluate(
        [
            Round(100, 96, 50, 48, 20, 20 / 0.96),
            Round(100, 100, 50, 50, 20, 20),
            Round(100, 104, 50, 52, 20, 20 / 1.04)
        ], seed: 1);

        Assert.Equal(4, result.CoefficientOfVariationPercent, 8);
        Assert.True(result.IsUnstable);
    }

    [Fact]
    public void PairedBenchmarkPublishesGn01AndGn02OnlyWhenLatencyExistsForEveryRound()
    {
        FrameStats[] before =
        [
            Stats(100, 50, 20), Stats(102, 51, 19), Stats(98, 49, 21)
        ];
        FrameStats[] after =
        [
            Stats(110, 55, 18), Stats(112, 56, 17), Stats(108, 54, 19)
        ];

        var result = BenchmarkSession.Evaluate(before, after, seed: 17);

        Assert.NotNull(result.GainIndex);
        Assert.Equal(Verdict.RealGain, result.GainIndex.Verdict);
        Assert.Equal(MetricQuality.Measured, GainIndexAnalysis.Sample(result.GainIndex, DateTimeOffset.UnixEpoch).Quality);
        Assert.Equal(MetricQuality.Measured, GainIndexAnalysis.StabilitySample(result.GainIndex, DateTimeOffset.UnixEpoch).Quality);
        LocalizedAssert.Contains("Ganho medido neste PC", "Measured gain on this PC", GainIndexAnalysis.Describe(result.GainIndex));

        var missingLatency = before.Select((stats, index) => index == 1 ? stats with { AveragePcLatencyMs = null } : stats).ToArray();
        Assert.Null(BenchmarkSession.Evaluate(missingLatency, after, seed: 17).GainIndex);
        Assert.Null(BenchmarkSession.Evaluate(before, [.. after, after[0]], seed: 17).GainIndex);
    }
}
