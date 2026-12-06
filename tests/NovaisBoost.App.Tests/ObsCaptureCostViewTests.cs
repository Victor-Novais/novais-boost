using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class ObsCaptureCostViewTests
{
    private static BenchmarkRun Run(double fps) => new("fixture", "fixture", DateTimeOffset.UnixEpoch,
        new FrameStats(1000, 10, fps, fps * 0.7, fps * 0.6, 1000 / fps, 11, 0), null);

    [Fact]
    public void CapturePairsAlternateWhichConditionComesFirst()
    {
        var order = new List<(ObsCaptureCondition, int)>();

        var runs = ObsCaptureCostView.CapturePairs(3, (condition, round) =>
        {
            order.Add((condition, round));
            return Run(condition == ObsCaptureCondition.Recording ? 195 : 200);
        });

        Assert.NotNull(runs);
        Assert.Equal([
            (ObsCaptureCondition.Stopped, 1), (ObsCaptureCondition.Recording, 1),
            (ObsCaptureCondition.Recording, 2), (ObsCaptureCondition.Stopped, 2),
            (ObsCaptureCondition.Stopped, 3), (ObsCaptureCondition.Recording, 3)
        ], order);
        Assert.Equal(3, runs.Value.Stopped.Count);
        Assert.Equal(3, runs.Value.Recording.Count);
    }

    [Fact]
    public void CancellationStopsWithoutGeneratingPartialComparison()
    {
        var calls = 0;

        var runs = ObsCaptureCostView.CapturePairs(3, (_, _) =>
        {
            calls++;
            return calls == 2 ? null : Run(200);
        });

        Assert.Null(runs);
        Assert.Equal(2, calls);
    }

    [Fact]
    public void RoundCountMatchesTheSharedBenchmarkLimits()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ObsCaptureCostView.CapturePairs(2, (_, _) => Run(200)));
        Assert.Throws<ArgumentOutOfRangeException>(() => ObsCaptureCostView.CapturePairs(6, (_, _) => Run(200)));
    }
}
