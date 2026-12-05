using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class FrameInsightsTests
{
    private static IReadOnlyList<FrameSample> Fixture()
    {
        using var reader = new StreamReader(Path.Combine(AppContext.BaseDirectory, "Fixtures", "presentmon-2.6.csv"));
        return FrameAnalysis.ReadPresentMonFrames(reader);
    }

    [Fact]
    public void PresentMonArgumentsTrackLatencyAndFrameType()
    {
        var arguments = PresentMonTool.Arguments("cs2.exe", @"C:\b\run.csv", 60);
        Assert.Contains("--track_pc_latency", arguments);
        Assert.Contains("--track_frame_type", arguments);
        Assert.Equal("cs2.exe", arguments[arguments.ToList().IndexOf("--process_name") + 1]);
        Assert.Equal("60", arguments[arguments.ToList().IndexOf("--timed") + 1]);
        Assert.DoesNotContain("--v2_metrics", arguments);
    }

    [Fact]
    public void MonitorArgumentsUseAnIsolatedSessionAndNeverStopAnExistingOne()
    {
        var arguments = PresentMonTool.MonitorArguments("cs2.exe", @"C:\temp\frames.csv", "NOVAIS-monitor-test");
        Assert.Equal("cs2.exe", arguments[arguments.ToList().IndexOf("--process_name") + 1]);
        Assert.Equal("NOVAIS-monitor-test", arguments[arguments.ToList().IndexOf("--session_name") + 1]);
        Assert.Contains("--terminate_on_proc_exit", arguments);
        Assert.DoesNotContain("--stop_existing_session", arguments);
    }

    [Fact]
    public void ReadsEveryPresentMon26Column()
    {
        var frames = Fixture();
        Assert.Equal(200, frames.Count);
        var first = frames[0];
        Assert.Equal(3, first.CpuBusyMs);
        Assert.Equal(3.9, first.CpuWaitMs!.Value, 6);
        Assert.Equal(4, first.GpuLatencyMs);
        Assert.Equal(5, first.GpuTimeMs);
        Assert.Equal(0.5, first.GpuWaitMs);
        Assert.Null(first.AnimationErrorMs);
        Assert.Null(first.PcLatencyMs);
        Assert.Equal(11, first.DisplayLatencyMs);
        Assert.True(first.Displayed);
        Assert.Equal("Application", first.FrameType);
        Assert.Equal("Hardware: Independent Flip", first.PresentMode);
        Assert.True(first.AllowsTearing);
        Assert.Equal(22, first.AllInputToPhotonMs);
        Assert.Equal(24, first.ClickToPhotonMs);
        Assert.False(frames[25].Displayed);
        Assert.Null(frames[25].DisplayLatencyMs);
        Assert.Equal("Intel XeSS-FG", frames[5].FrameType);
        Assert.Equal(18.5, frames[5].PcLatencyMs);
        Assert.Equal(-0.5, frames[2].AnimationErrorMs);
    }

    [Fact]
    public void InsightsCoverVariancePacingDropsQueueAndLatency()
    {
        var frames = Fixture();
        var insights = FrameInsightAnalysis.Compute(frames);
        var times = frames.Select(frame => frame.FrameTimeMs).ToArray();
        var mean = times.Average();
        var expectedStdDev = Math.Sqrt(times.Sum(time => (time - mean) * (time - mean)) / (times.Length - 1));
        Assert.Equal(expectedStdDev, insights.FrameTimeStdDevMs, 9);
        Assert.Equal(expectedStdDev / mean, insights.FrameTimeCv, 9);

        Assert.Equal(0.5, insights.AnimationErrorMs);
        Assert.Equal(0.5, insights.PacingMs);
        Assert.Equal(4, insights.DroppedFrames);
        Assert.Equal(2, insights.DroppedPercent);
        Assert.Equal(20, insights.GeneratedFrames);
        Assert.Equal(4, insights.RenderQueueMs);
        Assert.Equal(4 / 6.9, insights.RenderQueueFrames!.Value, 9);
        Assert.Equal("Hardware: Independent Flip", insights.PresentMode);
        Assert.True(insights.AllowsTearing);

        var latency = insights.Latency!;
        Assert.Equal(196, latency.Frames);
        Assert.Equal(3, latency.GameMs, 9);
        Assert.Equal(1, latency.QueueMs, 9);
        Assert.Equal(5, latency.RenderMs, 9);
        Assert.Equal(2, latency.DisplayMs, 9);
        Assert.Equal(11, latency.TotalMs, 9);
        Assert.Equal(latency.TotalMs, latency.GameMs + latency.QueueMs + latency.RenderMs + latency.DisplayMs, 9);
        Assert.Equal(18.5, latency.PcLatencyMs);
        Assert.Equal(24, latency.ClickToPhotonMs);
        Assert.Equal(22, latency.AllInputToPhotonMs);
    }

    [Fact]
    public void HistogramAndPercentileCurveDescribeTheWholeCapture()
    {
        var insights = FrameInsightAnalysis.Compute(Fixture());
        Assert.Equal(FrameInsightAnalysis.HistogramEdgesMs.Length, insights.Histogram.Count);
        Assert.Equal(200, insights.Histogram.Sum(bucket => bucket.Frames));
        Assert.Equal(100, insights.Histogram.Sum(bucket => bucket.Percent), 9);
        Assert.Equal(195, insights.Histogram.Single(bucket => bucket.FromMs <= 6.9 && bucket.ToMs > 6.9).Frames);
        Assert.Equal(5, insights.Histogram.Single(bucket => bucket.FromMs <= 20 && bucket.ToMs > 20).Frames);
        Assert.Null(insights.Histogram[^1].ToMs);
        Assert.Equal(FrameInsightAnalysis.CurvePercentiles.Length, insights.Percentiles.Count);
        Assert.True(insights.Percentiles.Zip(insights.Percentiles.Skip(1)).All(pair => pair.First.FrameTimeMs <= pair.Second.FrameTimeMs));
        Assert.Equal(6.9, insights.Percentiles.Single(point => point.Percentile == 0.5).FrameTimeMs, 9);
    }

    [Fact]
    public void MissingColumnsLeaveTheirInsightsEmptyAndPacingFallsBackToFrameDeltas()
    {
        var insights = FrameInsightAnalysis.Compute([.. Enumerable.Range(0, 40).Select(index => new FrameSample(index % 2 == 0 ? 10 : 12))]);
        Assert.Null(insights.AnimationErrorMs);
        Assert.Equal(2, insights.FrameTimeDeltaMeanMs, 9);
        Assert.Equal(2, insights.PacingMs, 9);
        Assert.Equal(2, insights.FrameTimeDeltaP95Ms, 9);
        Assert.Null(insights.DroppedFrames);
        Assert.Null(insights.DroppedPercent);
        Assert.Null(insights.GeneratedFrames);
        Assert.Null(insights.RenderQueueMs);
        Assert.Null(insights.Latency);
        Assert.Null(insights.PresentMode);
        Assert.Throws<InvalidDataException>(() => FrameInsightAnalysis.Compute([new FrameSample(5)]));
    }

    [Fact]
    public void RulesFlagDeepQueuesDroppedFramesAndUnevenPacingOnlyAboveTheirLimits()
    {
        FrameInsights Insights(double? queueFrames, double? droppedPercent, double pacing) => new(1, 0.1, [], [], pacing, pacing, pacing,
            droppedPercent is null ? null : 9, droppedPercent, null, queueFrames is null ? null : queueFrames * 7, queueFrames, null);

        Assert.Empty(FrameInsightAnalysis.Evaluate(Insights(1.9, 4.9, 1.0), 7));
        Assert.Empty(FrameInsightAnalysis.Evaluate(Insights(null, null, 0.5), 7));
        var findings = FrameInsightAnalysis.Evaluate(Insights(2, 5, 1.05), 7);
        Assert.Equal(["render-queue-deep", "frames-dropped", "frame-pacing-uneven"], findings.Select(finding => finding.Id));
        Assert.Equal([Severity.Warning, Severity.Warning, Severity.Info], findings.Select(finding => finding.Severity));
        Assert.All(findings, finding => Assert.False(string.IsNullOrWhiteSpace(finding.Recommendation)));
        Assert.Empty(FrameInsightAnalysis.Evaluate(Insights(null, null, 5), 0));
    }

    [Fact]
    public void PresentationRulesRequireComposedFlipOrMpoAndStutterEvidence()
    {
        var composed = Enumerable.Range(0, 100).Select(index => new FrameSample(10)
        {
            PresentMode = index < 80 ? "Composed: Flip" : "Hardware: Independent Flip"
        }).ToArray();
        var composedFinding = Assert.Single(FrameInsightAnalysis.Evaluate(FrameInsightAnalysis.Compute(composed), 10));
        Assert.Equal("composed-flip", composedFinding.Id);
        Assert.Equal(Severity.Info, composedFinding.Severity);
        Assert.Contains("80", composedFinding.Detail);

        var mpo = Enumerable.Range(0, 100).Select(index => new FrameSample(index < 2 ? 40 : 8)
        {
            PresentMode = "Hardware_Composed_Independent_Flip"
        }).ToArray();
        var mpoFinding = Assert.Single(FrameInsightAnalysis.Evaluate(FrameInsightAnalysis.Compute(mpo), 8));
        Assert.Equal("mpo-frame-stutter", mpoFinding.Id);
        Assert.Equal(0, mpoFinding.Penalty);
        Assert.True(mpoFinding.Detail.Contains("coocorrência", StringComparison.OrdinalIgnoreCase) ||
            mpoFinding.Detail.Contains("co-occurrence", StringComparison.OrdinalIgnoreCase));

        var noMpo = mpo.Select(frame => frame with { PresentMode = "Hardware: Independent Flip" }).ToArray();
        Assert.Empty(FrameInsightAnalysis.Evaluate(FrameInsightAnalysis.Compute(noMpo), 8));
    }

    [Fact]
    public void V2MetricsLayoutUsesDisplayLatencyAndDisplayedTime()
    {
        const string csv = "Application,FrameTime,CPUBusy,CPUWait,GPULatency,GPUTime,GPUBusy,GPUWait,DisplayLatency,DisplayedTime,AnimationError\n" +
            "game.exe,10,4,6,5,3,3,0,12,10,0.25\n" +
            "game.exe,10,4,6,5,3,3,0,NA,NA,NA\n";
        var frames = FrameAnalysis.ReadPresentMonFrames(new StringReader(csv));
        Assert.Equal(12, frames[0].DisplayLatencyMs);
        Assert.True(frames[0].Displayed);
        Assert.False(frames[1].Displayed);
        Assert.Equal(0.25, frames[0].AnimationErrorMs);
        Assert.Equal(5, frames[0].GpuLatencyMs);
    }
}
