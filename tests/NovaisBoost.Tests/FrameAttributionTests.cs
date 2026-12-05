using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class FrameAttributionTests
{
    [Fact]
    public void EveryFrameOverThresholdReceivesTheHighestNearbyProcessOrUnavailable()
    {
        FrameSample[] frames = [new(10), new(40), new(10), new(55)];
        ProcessActivitySample[] activity =
        [
            new(0.05, "game", 20, 0),
            new(0.06, "disk-indexer", 1, 20 * 1024 * 1024),
            new(0.10, "updater", 5, 0)
        ];

        var result = FrameAttribution.Match(frames, activity, thresholdMs: 30, windowSeconds: 0.01);

        Assert.Equal(2, result.Count);
        Assert.Equal("disk-indexer", result[0].Process);
        Assert.Equal(20 * 1024 * 1024, result[0].IoBytesPerSecond);
        Assert.Null(result[1].Process);
    }

    [Fact]
    public void WarmupOffsetIsIncludedWhenMatchingSamples()
    {
        FrameSample[] frames = [new(40)];
        ProcessActivitySample[] activity = [new(10.04, "updater", 5, 0)];

        var result = FrameAttribution.Match(frames, activity, thresholdMs: 30, warmupSeconds: 10, windowSeconds: 0.001);

        Assert.Equal("updater", Assert.Single(result).Process);
    }

    [Fact]
    public void RequiresAFrameAboveTheThresholdAndIncludesTheWindowBoundary()
    {
        var equalFrame = FrameAttribution.Match([new FrameSample(30)], [new(0.03, "boundary", 1, 0)], 30);
        var boundarySample = FrameAttribution.Match([new FrameSample(500)], [new(1.0, "boundary", 1, 0)], 30);

        Assert.Empty(equalFrame);
        Assert.Equal("boundary", Assert.Single(boundarySample).Process);
    }

    [Fact]
    public void ChoosesTheNearestEqualScoreSampleAndWeightsIoAtTenPointsPerMebibyte()
    {
        var nearest = FrameAttribution.Match([new FrameSample(1000)],
            [new(0.9, "nearest", 10, 0), new(0.875, "farther", 10, 0)], 30, windowSeconds: 0.2);
        var weighted = FrameAttribution.Match([new FrameSample(40)],
            [new(0.04, "cpu-bound", 100, 0), new(0.04, "io-bound", 30, 5 * 1024 * 1024)], 30);

        Assert.Equal("nearest", Assert.Single(nearest).Process);
        Assert.Equal("cpu-bound", Assert.Single(weighted).Process);
    }

    [Fact]
    public void AcceptsCpuOnlyAndIoOnlyActivityButRejectsInvalidOrZeroActivity()
    {
        var cpuOnly = FrameAttribution.Match([new FrameSample(40)], [new(0.04, "cpu-only", 1, null)], 30);
        var ioOnly = FrameAttribution.Match([new FrameSample(40)], [new(0.04, "io-only", 0, 32 * 1024)], 30);
        var negativeIo = FrameAttribution.Match([new FrameSample(40)], [new(0.04, "invalid-io", 20, -1024 * 1024)], 30);
        var idle = FrameAttribution.Match([new FrameSample(40)], [new(0.04, "idle", 0, 0)], 30);

        Assert.Equal("cpu-only", Assert.Single(cpuOnly).Process);
        Assert.Equal("io-only", Assert.Single(ioOnly).Process);
        Assert.Null(Assert.Single(negativeIo).Process);
        Assert.Null(Assert.Single(idle).Process);
    }

    [Fact]
    public void RejectsInvalidThresholdWarmupAndWindowValues()
    {
        var frames = Array.Empty<FrameSample>();
        var activity = Array.Empty<ProcessActivitySample>();

        Assert.Throws<ArgumentOutOfRangeException>(() => FrameAttribution.Match(frames, activity, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => FrameAttribution.Match(frames, activity, 1, warmupSeconds: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => FrameAttribution.Match(frames, activity, 1, windowSeconds: 0));
    }

    [Fact]
    public void ZeroActivityDoesNotProduceAnArbitraryProcessAttribution()
    {
        FrameSample[] frames = [new(40)];
        ProcessActivitySample[] activity = [new(0.04, "idle-process", 0, 0)];

        var result = FrameAttribution.Match(frames, activity, thresholdMs: 30);

        Assert.Null(Assert.Single(result).Process);
    }
}
