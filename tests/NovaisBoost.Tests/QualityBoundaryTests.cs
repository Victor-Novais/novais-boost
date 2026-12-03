using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class QualityBoundaryTests
{
    private const long Gib = 1_073_741_824;

    [Theory]
    [InlineData(79, null)]
    [InlineData(80, Severity.Warning)]
    [InlineData(89, Severity.Warning)]
    [InlineData(90, Severity.Critical)]
    public void MemoryPressureThresholdsUseInclusivePercentages(int used, Severity? severity)
    {
        var fixture = DiagnosticsTests.HealthyPc();
        var memory = fixture.Memory! with { TotalBytes = 100 * Gib, AvailableBytes = (100 - used) * Gib };
        var report = Evaluate(fixture with { Memory = memory, TopProcesses = [] });
        var finding = report.Findings.SingleOrDefault(item => item.Id == "memory-pressure");
        Assert.Equal(severity, finding?.Severity);
        if (finding is not null)
            Assert.Equal("Pouca memória livre para jogos.", finding.Detail);
    }

    [Theory]
    [InlineData(true, 9, Severity.Critical)]
    [InlineData(true, 10, Severity.Warning)]
    [InlineData(true, 14, Severity.Warning)]
    [InlineData(true, 15, null)]
    [InlineData(false, 9, Severity.Info)]
    [InlineData(false, 10, null)]
    public void DiskSpaceUsesSeparateThresholdsForTheSystemVolume(bool system, int free, Severity? severity)
    {
        var fixture = DiagnosticsTests.HealthyPc();
        var report = Evaluate(fixture with { Volumes = [new VolumeInfo("D:", 100 * Gib, free * Gib, system)] });
        var finding = report.Findings.SingleOrDefault();
        Assert.Equal(severity, finding?.Severity);
        if (finding is not null)
        {
            Assert.Equal(system ? "system-disk-space" : "disk-space-d", finding.Id);
            Assert.Equal(FindingCategory.Storage, finding.Category);
            Assert.Contains("D:", finding.Title, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData(4900, true)]
    [InlineData(4901, false)]
    [InlineData(0, true)]
    public void ProfileCheckUsesTheRatedSpeedAndAllowsOneHundredMtsDifference(int rated, bool flagged)
    {
        var fixture = DiagnosticsTests.HealthyPc();
        var measured = fixture.Memory!.Modules[0] with { ConfiguredMts = 4800, RatedMts = rated };
        var other = fixture.Memory.Modules[1];
        var report = Evaluate(fixture with { Memory = fixture.Memory with { Modules = [measured, other] } });
        Assert.Equal(flagged, report.Findings.Any(item => item.Id == "xmp-expo-likely"));
        Assert.Equal(rated == 4901, report.Findings.Any(item => item.Id == "xmp-expo"));
    }

    [Theory]
    [InlineData(9.0, 7.5, Bottleneck.Gpu)]
    [InlineData(8.9, 7.4, Bottleneck.CpuOrSystem)]
    [InlineData(7.5, 7.4, Bottleneck.CpuOrSystem)]
    [InlineData(7.4, 7.5, Bottleneck.CpuOrSystem)]
    [InlineData(7.4, 7.4, Bottleneck.FrameLimit)]
    public void BottleneckBoundariesUseBothComponents(double gpu, double cpu, Bottleneck expected)
    {
        FrameSample[] frames = [.. Enumerable.Repeat(new FrameSample(10, cpu, gpu, 17, 25), 10), new(0, 1, 1, 99, 99)];
        var stats = FrameAnalysis.Compute(frames);
        Assert.Equal(expected, stats.Bottleneck);
        Assert.Equal(10, stats.Frames);
        Assert.Equal(0.1, stats.DurationSeconds, 8);
        Assert.Equal(gpu * 10, stats.GpuBusyPercent!.Value, 6);
        Assert.Equal(cpu * 10, stats.CpuBusyPercent!.Value, 6);
        Assert.Equal(17, stats.AveragePcLatencyMs);
        Assert.Equal(25, stats.AverageClickToPhotonMs);
    }

    [Fact]
    public void WarmupIgnoresNegativeSamplesAndDropsTheFrameThatCrossesTheBoundary()
    {
        FrameSample[] frames = [new(-100), new(250), new(750), new(100), new(300)];
        Assert.Equal([100d, 300d], FrameAnalysis.SkipWarmup(frames, 1).Select(frame => frame.FrameTimeMs));
        Assert.Equal([300d], FrameAnalysis.SkipWarmup(frames, 1.01).Select(frame => frame.FrameTimeMs));
    }

    [Theory]
    [InlineData(BenchmarkMetric.AverageFps, 101, Verdict.RealGain)]
    [InlineData(BenchmarkMetric.AverageFps, 99, Verdict.Worse)]
    [InlineData(BenchmarkMetric.AverageFps, 100.9, Verdict.WithinNoise)]
    [InlineData(BenchmarkMetric.P99FrameTimeMs, 99, Verdict.RealGain)]
    [InlineData(BenchmarkMetric.P99FrameTimeMs, 101, Verdict.Worse)]
    public void ConstantBenchmarkRoundsUseMagnitudeAndMetricDirection(BenchmarkMetric metric, double after, Verdict verdict)
    {
        var result = BenchmarkSession.Compare(metric, [100, 100, 100], [after, after, after], new Random(1));
        Assert.Equal(verdict, result.Verdict);
        Assert.Equal(after - 100, result.ChangePercent, 6);
        Assert.Equal(result.ChangePercent, result.CiLowPercent, 6);
        Assert.Equal(result.ChangePercent, result.CiHighPercent, 6);
        Assert.Null(result.EffectSize);
    }

    [Theory]
    [InlineData(FindingCategory.Stability, "whea-fatal,whea-corrected,crashes,psu-undersized,gpu-tdr,microcode-outdated,microcode-update")]
    [InlineData(FindingCategory.Memory, "memory-unreadable,memory-pressure,memory-slow,wsl-vm,nonpaged-pool,single-channel,ram-same-channel,xmp-expo,xmp-expo-likely")]
    [InlineData(FindingCategory.Graphics, "hybrid-gpu,resizable-bar,hags,gpu-thermal,gpu-power-limit,gpu-pcie")]
    [InlineData(FindingCategory.Display, "refresh-rate,display-hdmi,vrr-off")]
    [InlineData(FindingCategory.Power, "on-battery,power-plan,custom-power-plan,cpu-throttling,cpu-below-base")]
    [InlineData(FindingCategory.Network, "wifi,link-speed,nic-rss-off,nic-buffers")]
    [InlineData(FindingCategory.Software, "overlays,other-optimizers")]
    [InlineData(FindingCategory.Storage, "disk-reliability,system-disk-space,system-hdd,game-on-hdd,trim-off,pagefile-off,pagefile-hdd")]
    [InlineData(FindingCategory.Windows, "unknown,game-mode")]
    public void FindingsAreAssignedToTheCategoryThatCapsTheirPenalty(FindingCategory expected, string ids) =>
        Assert.All(ids.Split(','), id => Assert.Equal(expected, Diagnostics.CategoryOf(id)));

    [Fact]
    public void StorageSizesKeepUsefulPrecisionAndPortugueseDecimalSeparator()
    {
        Assert.Equal("1,5 GB", Diagnostics.Gb(Gib + Gib / 2));
        Assert.Equal("9,4 GB", Diagnostics.Gb(9 * Gib + 2 * Gib / 5));
        Assert.Equal("10 GB", Diagnostics.Gb(10 * Gib + 2 * Gib / 5));
    }

    [Fact]
    public void SummariesUseSampleDeviationAndReportTheEffectInItsOriginalDirection()
    {
        Assert.Equal(new MetricSummary(5, 0, 1), BenchmarkSession.Summarize([5]));
        Assert.Equal(new MetricSummary(12, 2, 3), BenchmarkSession.Summarize([10, 12, 14]));
        var result = BenchmarkSession.Compare(BenchmarkMetric.P99FrameTimeMs, [18, 20, 22], [8, 10, 12], new Random(1));
        Assert.Equal(-5, result.EffectSize);
        Assert.Equal(-50, result.ChangePercent);
        Assert.True(result.CiLowPercent < result.ChangePercent);
        Assert.True(result.CiHighPercent > result.ChangePercent);
        Assert.Equal(Verdict.RealGain, result.Verdict);
    }

    [Theory]
    [InlineData(1.9, 4.9, 1.9, 4.9, null, null)]
    [InlineData(2, 4.9, 2, 4.9, Severity.Warning, Severity.Warning)]
    [InlineData(1.9, 5, 1.9, 5, Severity.Warning, Severity.Warning)]
    [InlineData(2, 9.9, 1.9, 4.9, Severity.Warning, null)]
    [InlineData(1.9, 10, 1.9, 4.9, Severity.Critical, null)]
    public void DpcAndInterruptChecksUseAverageOrPeak(double dpc, double peak, double isr, double isrPeak,
        Severity? dpcSeverity, Severity? isrSeverity)
    {
        var findings = LatencyRules.Evaluate(new LatencySample(dpc, peak, isr, isrPeak, 0, 0, 1));
        Assert.Equal(dpcSeverity, findings.SingleOrDefault(item => item.Id == "dpc-high")?.Severity);
        Assert.Equal(isrSeverity, findings.SingleOrDefault(item => item.Id == "isr-high")?.Severity);
    }

    private static DiagnosticReport Evaluate(HardwareSnapshot snapshot) => Diagnostics.Evaluate(snapshot, DiagnosticsTests.Today);
}
