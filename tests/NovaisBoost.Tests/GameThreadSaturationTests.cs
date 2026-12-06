using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Tests;

public sealed class GameThreadSaturationTests
{
    [Fact]
    public void ReportsBusiestKnownGameThreadAndWarnsOnlyAboveNinetyPercent()
    {
        var analyzer = new GameThreadSaturationAccumulator([Game(), Obs()]);
        var kernel = new KernelLatencyAccumulator(gameSaturation: analyzer);
        AddSlices(kernel.Add, sliceMicroseconds: 160_000, count: 6);
        kernel.Add(new KernelEvent(KernelEventKind.ContextSwitch, 0, ThreadId: 70, ProcessId: 43,
            ProcessName: "obs64.exe", TimestampMicroseconds: 970_000));
        kernel.Add(new KernelEvent(KernelEventKind.ContextSwitch, 0, ThreadId: 1, ProcessId: 4,
            ProcessName: "System", TimestampMicroseconds: 990_000, OldThreadId: 70,
            OldProcessId: 43, OldProcessName: "obs64.exe"));
        var report = kernel.Build(TimeSpan.FromSeconds(1));

        var busiest = Assert.Single(report.GameSaturation!.Games);
        Assert.Equal(55, busiest.ThreadId);
        Assert.Equal(96, busiest.CpuPercent, 9);
        Assert.Equal(6, busiest.CompletedSlices);
        Assert.Equal("game-thread-limit", Assert.Single(report.GameSaturation.Findings).Id);
        Assert.Equal(FindingCategory.Power, report.GameSaturation.Findings[0].Category);
        Assert.Equal(96, ExistingMetrics.DriverLatency(report, DateTimeOffset.UnixEpoch)
            .Single(sample => sample.MetricId == "CP-22").Value);
    }

    [Fact]
    public void ExactlyNinetyPercentDoesNotTriggerAndPartialSlicesAreOmitted()
    {
        var analyzer = new GameThreadSaturationAccumulator([Game()]);
        AddSlices(analyzer.Add, sliceMicroseconds: 150_000, count: 6);
        analyzer.Add(new KernelEvent(KernelEventKind.ContextSwitch, 0, ThreadId: 56, ProcessId: 42,
            ProcessName: "cs2.exe", TimestampMicroseconds: 900_000));
        var report = analyzer.Build(TimeSpan.FromSeconds(1));

        var busiest = Assert.Single(report.Games);
        Assert.Equal(90, busiest.CpuPercent, 9);
        Assert.Empty(report.Findings);
    }

    [Fact]
    public void UnknownProcessesAndIncompleteIntervalsRemainUnavailable()
    {
        var analyzer = new GameThreadSaturationAccumulator([Game()]);
        analyzer.Add(new KernelEvent(KernelEventKind.ContextSwitch, 0, ThreadId: 55, ProcessId: 42,
            ProcessName: "unknown.exe", TimestampMicroseconds: 0));
        analyzer.Add(new KernelEvent(KernelEventKind.ContextSwitch, 0, ThreadId: 56, ProcessId: 42,
            ProcessName: "cs2.exe", TimestampMicroseconds: 10));
        analyzer.Add(new KernelEvent(KernelEventKind.ContextSwitch, 0, ThreadId: 57, ProcessId: 43,
            ProcessName: "obs64.exe", TimestampMicroseconds: 20));
        var report = analyzer.Build(TimeSpan.FromSeconds(1));
        Assert.Empty(report.Games);
        Assert.Empty(report.Findings);

        var metric = ExistingMetrics.DriverLatency(new KernelLatencyReport(TimeSpan.FromSeconds(1), 0, [], [], [])
            { GameSaturation = report }, DateTimeOffset.UnixEpoch).Single(sample => sample.MetricId == "CP-22");
        Assert.Null(metric.Value);
        Assert.Equal(MetricQuality.Unavailable, metric.Quality);
    }

    [Fact]
    public void TerminatedThreadIdReuseDoesNotCombineDifferentThreadLifetimes()
    {
        var analyzer = new GameThreadSaturationAccumulator([Game()]);
        AddSlices(analyzer.Add, sliceMicroseconds: 140_000, count: 6);
        analyzer.Add(new KernelEvent(KernelEventKind.ContextSwitch, 0, ThreadId: 1, ProcessId: 4,
            ProcessName: "System", TimestampMicroseconds: 840_000, OldThreadId: 55,
            OldProcessId: 42, OldProcessName: "cs2.exe", OldThreadTerminated: true));
        analyzer.Add(new KernelEvent(KernelEventKind.ContextSwitch, 0, ThreadId: 55, ProcessId: 42,
            ProcessName: "cs2.exe", TimestampMicroseconds: 840_000));
        analyzer.Add(new KernelEvent(KernelEventKind.ContextSwitch, 0, ThreadId: 1, ProcessId: 4,
            ProcessName: "System", TimestampMicroseconds: 940_000, OldThreadId: 55,
            OldProcessId: 42, OldProcessName: "cs2.exe"));

        var report = analyzer.Build(TimeSpan.FromSeconds(1));
        Assert.Equal(10, Assert.Single(report.Games).CpuPercent, 9);
        Assert.Empty(report.Findings);
    }

    [Theory]
    [InlineData("pt-BR")]
    [InlineData("en-US")]
    public void SaturationTextDisclosesThatTheLogicalMainThreadIsUnknown(string language)
    {
        var text = Strings.In(language, "kernel.threadSaturationDetail");
        Assert.Contains(language == "pt-BR" ? "não identifica" : "does not identify", text);
    }

    private static GameDefinition Game() => new("cs2", "Counter-Strike 2", ["cs2.exe"], "VAC", null, [], []);
    private static GameDefinition Obs() => new("obs", "OBS Studio", ["obs64.exe"], "none", null, [], []);

    private static void AddSlices(Action<KernelEvent> add, int sliceMicroseconds, int count)
    {
        for (var index = 0; index < count; index++)
        {
            var start = (double)index * sliceMicroseconds;
            var end = start + sliceMicroseconds;
            add(new KernelEvent(KernelEventKind.ContextSwitch, 0, ThreadId: 55, Processor: 0,
                TimestampMicroseconds: start, ProcessId: 42, ProcessName: "cs2.exe"));
            add(new KernelEvent(KernelEventKind.ContextSwitch, 0, ThreadId: 1, Processor: 0,
                TimestampMicroseconds: end, ProcessId: 4, ProcessName: "System", OldThreadId: 55,
                OldProcessId: 42, OldProcessName: "cs2.exe"));
        }
    }
}
