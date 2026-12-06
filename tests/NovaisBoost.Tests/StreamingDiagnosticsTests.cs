using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Tests;

public sealed class StreamingDiagnosticsTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void EncoderSaturationRequiresThreeConsecutiveHighSamplesForSameEngine()
    {
        var saturated = new[] { Encoder(96, 0), Encoder(97, 1), Encoder(95, 2) };
        var interrupted = new[] { Encoder(96, 0), Encoder(90, 1), Encoder(97, 2), Encoder(95, 3) };
        var missingAdapter = new[] { Encoder(96, 0, null), Encoder(97, 1, null), Encoder(99, 2, null) };

        Assert.Contains(Analyze(encoder: saturated), finding => finding.Id == "encoder-saturated");
        Assert.DoesNotContain(Analyze(encoder: interrupted), finding => finding.Id == "encoder-saturated");
        Assert.DoesNotContain(Analyze(encoder: missingAdapter), finding => finding.Id == "encoder-saturated");
    }

    [Fact]
    public void StreamCongestionRequiresActiveOutputSkippedFrameDeltaAndCongestion()
    {
        var valid = new[] { Status(10, 0), Status(12, 1) };
        var noCongestion = new[] { Status(10, 0), Status(12, 1) with { Congestion = 0 } };
        var belowThreshold = new[] { Status(10, 0), Status(12, 1) with { Congestion = 0.049 } };
        var noFrameDelta = new[] { Status(10, 0), Status(10, 1) };
        var inactive = new[] { Status(10, 0), Status(12, 1) with { Active = false } };

        Assert.Contains(Analyze(statuses: valid), finding => finding.Id == "stream-output-congestion");
        Assert.DoesNotContain(Analyze(statuses: noCongestion), finding => finding.Id == "stream-output-congestion");
        Assert.DoesNotContain(Analyze(statuses: belowThreshold), finding => finding.Id == "stream-output-congestion");
        Assert.DoesNotContain(Analyze(statuses: noFrameDelta), finding => finding.Id == "stream-output-congestion");
        Assert.DoesNotContain(Analyze(statuses: inactive), finding => finding.Id == "stream-output-congestion");
    }

    [Fact]
    public void SharedGpuRuleRequiresObsGameSameAdapterAndGameAtNormalOrLowerPriority()
    {
        var sameGpu = new[]
        {
            new StreamingGpuProcessReading(1, "obs64", "0x0_0x1", 15, PriorityLevel.Normal),
            new StreamingGpuProcessReading(2, "game.exe", "0x0_0x1", 60, PriorityLevel.Normal)
        };
        var separateGpu = new[] { sameGpu[0], sameGpu[1] with { Adapter = "0x0_0x2" } };
        var priorityRaised = new[] { sameGpu[0], sameGpu[1] with { Priority = PriorityLevel.AboveNormal } };

        Assert.Contains(Analyze(gpu: sameGpu), finding => finding.Id == "stream-shared-gpu-priority");
        Assert.DoesNotContain(Analyze(gpu: separateGpu), finding => finding.Id == "stream-shared-gpu-priority");
        Assert.DoesNotContain(Analyze(gpu: priorityRaised), finding => finding.Id == "stream-shared-gpu-priority");
    }

    [Fact]
    public void GpuCounterMappingUsesPidAndAdapterAndIgnoresUnknownProcesses()
    {
        var counters = new[]
        {
            ("pid_1_luid_0x0_0x1_phys_0_eng_0_engtype_3D", 15d),
            ("pid_2_luid_0x0_0x1_phys_0_eng_0_engtype_3D", 35d),
            ("pid_3_luid_0x0_0x1_phys_0_eng_0_engtype_3D", 50d)
        };
        var processes = new[]
        {
            new StreamingProcessInfo(1, "obs64", PriorityLevel.Normal),
            new StreamingProcessInfo(2, "game", PriorityLevel.BelowNormal)
        };

        var reading = Assert.Single(StreamingDiagnostics.MapGpuProcesses(counters, processes, ["game.exe"]),
            item => item.ProcessId == 2);

        Assert.Equal("0x0_0x1", reading.Adapter);
        Assert.Equal(35, reading.UtilizationPercent);
        Assert.Equal(PriorityLevel.BelowNormal, reading.Priority);
    }

    private static IReadOnlyList<Finding> Analyze(IReadOnlyList<MetricSample>? encoder = null,
        IReadOnlyList<ObsStreamStatus>? statuses = null, IReadOnlyList<StreamingGpuProcessReading>? gpu = null) =>
        StreamingDiagnostics.Evaluate(encoder ?? [], statuses ?? [], gpu ?? [], ["game.exe"]);

    private static MetricSample Encoder(double value, int second, string? adapter = "adapter-1") =>
        new("ST-01", Start.AddSeconds(second), value, "fake encoder", MetricQuality.Measured, adapter);

    private static ObsStreamStatus Status(double skipped, int second) =>
        new(Start.AddSeconds(second), true, false, 0.2, skipped, 100);
}
