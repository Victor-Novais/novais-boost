using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Tests;

public sealed class PdhDerivedMetricsTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    private static CpuCounterSnapshot Snapshot(double? limit = 100) => new(
        [("0,0", 90), ("0,1", 70), ("0,2", 10), ("0,3", 30), ("0,_Total", 50), ("_Total", 50)],
        [("0,0", 120), ("0,1", 110), ("0,2", 80), ("0,3", 90), ("_Total", 100)],
        [("0,0", 3000), ("0,1", 3000), ("0,2", 2000), ("0,3", 2000), ("_Total", 2500)],
        [("_Total", 40)], [("_Total", 5)], [("_Total", 1)], limit);

    [Fact]
    public void HybridCpuSplitsLoadBetweenPerformanceAndEfficiencyCores()
    {
        var topology = new CpuTopology([new CpuSetInfo(256, 1, 0, 0, 0), new CpuSetInfo(257, 1, 0, 0, 1),
            new CpuSetInfo(258, 0, 0, 0, 2), new CpuSetInfo(259, 0, 0, 0, 3)], new Dictionary<byte, long>());
        var samples = CpuCoreMetrics.Samples(Snapshot(), topology, At).ToArray();
        double Value(string id, string? dimension = null) => samples.Single(sample => sample.MetricId == id && sample.Dimension == dimension).Value!.Value;

        Assert.Equal(4, samples.Count(sample => sample.MetricId == "CP-02"));
        Assert.DoesNotContain(samples, sample => sample.Dimension?.Contains("_Total", StringComparison.Ordinal) == true);
        Assert.Equal(80, Value("CP-04"));
        Assert.Equal(20, Value("CP-05"));
        Assert.Equal(3600, Value("CP-07", "0,0"));
        Assert.Equal(1600, Value("CP-07", "0,2"));
        Assert.Equal(2500, Value("CP-06"));
        Assert.Equal(0, Value("CP-11"));
        Assert.Equal(40, Value("CP-14", "C1"));
        Assert.Equal(1, Value("CP-14", "C3"));
        var catalog = MetricCatalog.LoadEmbedded();
        Assert.All(samples, sample => Assert.Equal("pdh-cpu", catalog.Find(sample.MetricId)!.Collector));
    }

    [Fact]
    public void NonHybridCpuHasNoEfficiencyCoresAndThrottlingFollowsThePerformanceLimit()
    {
        var samples = CpuCoreMetrics.Samples(Snapshot(limit: 72), null, At).ToArray();
        Assert.Equal(50, samples.Single(sample => sample.MetricId == "CP-04").Value);
        Assert.Equal(MetricQuality.Unavailable, samples.Single(sample => sample.MetricId == "CP-05").Quality);
        Assert.Equal(1, samples.Single(sample => sample.MetricId == "CP-11").Value);
        var unknown = CpuCoreMetrics.Samples(new CpuCounterSnapshot([], [], [], [], [], [], null), null, At).ToArray();
        Assert.All(unknown, sample => Assert.Equal(MetricQuality.Unavailable, sample.Quality));
        Assert.Equal(["CP-06", "CP-11", "CP-14", "CP-14", "CP-14", "CP-04", "CP-05"], unknown.Select(sample => sample.MetricId));
    }

    [Fact]
    public void DiskCountersBecomeLatencyQueueActiveTimeAndProcessIo()
    {
        var samples = DiskCounterMetrics.Samples(0.0025, 3, 40,
            [("_Total", 900), ("Idle", 0), ("game", 500), ("steam", 300), ("chrome", 100), ("explorer", 0)], At).ToArray();
        double? Value(string id, string? dimension = null) => samples.Single(sample => sample.MetricId == id && sample.Dimension == dimension).Value;
        Assert.Equal(2.5, Value("DK-07")!.Value, 9);
        Assert.Equal(3, Value("DK-08"));
        Assert.Equal(60, Value("DK-09"));
        Assert.Equal(900, Value("SY-12"));
        Assert.Equal(["game", "steam", "chrome"], samples.Where(sample => sample.MetricId == "SY-12" && sample.Dimension is not null).Select(sample => sample.Dimension));
        Assert.Equal(100, DiskCounterMetrics.Samples(null, null, -5, [], At).Single(sample => sample.MetricId == "DK-09").Value);
        Assert.All(DiskCounterMetrics.Samples(null, null, null, [], At), sample => Assert.Equal(MetricQuality.Unavailable, sample.Quality));
    }

    [Fact]
    public void GpuEnginesSumProcessesPerEngineAndKeepTheBusiestEngineOfEachType()
    {
        var samples = GpuEngineMetrics.Samples(
        [
            ("pid_100_luid_0x00000000_0x0000D1AA_phys_0_eng_0_engtype_3D", 40),
            ("pid_200_luid_0x00000000_0x0000D1AA_phys_0_eng_0_engtype_3D", 35),
            ("pid_100_luid_0x00000000_0x0000D1AA_phys_0_eng_1_engtype_3D", 10),
            ("pid_300_luid_0x00000000_0x0000D1AA_phys_0_eng_0_engtype_3D", 60),
            ("pid_100_luid_0x00000000_0x0000D1AA_phys_0_eng_5_engtype_Copy", 3),
            ("pid_100_luid_0x00000000_0x0000F00D_phys_0_eng_0_engtype_3D", 20),
            ("not an engine", 99)
        ], At).ToArray();
        Assert.Equal(100, samples.Single(sample => sample.Dimension == "3D").Value);
        Assert.Equal(3, samples.Single(sample => sample.Dimension == "Copy").Value);
        Assert.Equal(2, samples.Length);
        var none = Assert.Single(GpuEngineMetrics.Samples([], At));
        Assert.Equal(MetricQuality.Unavailable, none.Quality);
    }
}
