using System.Globalization;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Tests;

public sealed class MetricCollectorTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void MetricCatalogIsComplete()
    {
        var catalog = MetricCatalog.LoadEmbedded();
        Assert.Empty(MetricCollectors.Problems(catalog));
        Assert.Equal(156, catalog.Coverage.Total);
        Assert.Equal(MetricCollectors.Published.Values.Sum(ids => ids.Count), catalog.Coverage.Native);
        Assert.Equal(137, catalog.Coverage.Native);
        Assert.Equal(15, catalog.Coverage.Bridge);
        Assert.Equal(4, catalog.Coverage.Declared);
        Assert.True(catalog.Coverage.Native >= 68);
    }

    [Fact]
    public void CatalogProblemsNameEveryMismatch()
    {
        var catalog = MetricCatalog.LoadEmbedded();
        var metrics = System.Text.Json.Nodes.JsonNode.Parse(Resource())!.AsArray();
        metrics.Single(node => node!["id"]!.GetValue<string>() == "FR-01")!["collector"] = "pdh";
        var declared = metrics.Single(node => node!["id"]!.GetValue<string>() == "SY-05")!;
        declared["state"] = "declared";
        var problems = MetricCollectors.Problems(MetricCatalog.Parse(metrics.ToJsonString()));
        Assert.Contains(problems, problem => problem.StartsWith("FR-01 is native", StringComparison.Ordinal));
        Assert.Contains(problems, problem => problem.StartsWith("SY-05 is published by guardian but declared", StringComparison.Ordinal));
        Assert.Empty(MetricCollectors.Problems(catalog));
    }

    [Fact]
    public void HardwareSnapshotPublishesOnlyItsRegisteredMetrics()
    {
        var pc = DiagnosticsTests.HealthyPc() with
        {
            CapturedAt = At,
            Gpus = [new GpuInfo("NVIDIA GeForce RTX 4070", "32.0", null, 12L << 30, true, new PcieLink(16, 16, 4, 4),
                new GpuSensors(60, 90, GpuSensors.SwPowerCap, 6L << 30)
                {
                    GraphicsClockMhz = 2505, SmClockMhz = 2490, MemoryClockMhz = 10501, PowerWatts = 180.5, PowerLimitWatts = 200,
                    MemoryControllerPercent = 50, MemoryBusWidthBits = 192
                })],
            Flags = new SystemFlags(true, true, false, true, ["Windows Defender"]),
            Deep = new DeepInfo(TrimEnabled: true, Reliability: [new DiskReliability("NVMe", 40, 70, 3, 0, 1000)],
                Nics: [new NicTuning("Realtek", true, 512)])
        };
        var samples = ExistingMetrics.Hardware(pc, "X64").ToArray();
        AssertOwned("hardware", samples.Where(sample => MetricCollectors.Published["hardware"].Contains(sample.MetricId, StringComparer.Ordinal)).ToArray());
        Assert.Contains(samples, sample => sample.MetricId == "SY-20" && sample.Text == "Windows Defender");
        Assert.Contains(samples, sample => sample.MetricId == "DK-12" && sample.Value == 0);
        Assert.Contains(samples, sample => sample.MetricId == "GP-13" && sample.Value == 6L << 30);
        Assert.Equal(1, samples.Single(sample => sample.MetricId == "SY-19").Value);
        Assert.Equal(2505, samples.Single(sample => sample.MetricId == "GP-02").Value);
        Assert.Equal(200, samples.Single(sample => sample.MetricId == "GP-09").Value);
        var bandwidth = samples.Single(sample => sample.MetricId == "GP-15");
        Assert.Equal(MetricQuality.Estimated, bandwidth.Quality);
        Assert.Equal(192 / 8d * 10_501e6 * 2 * 0.5, bandwidth.Value!.Value, 3);
        Assert.Null(new GpuSensors(1, 1, 0) { MemoryClockMhz = 1, MemoryBusWidthBits = 64 }.MemoryBandwidthBytesPerSecond);
        Assert.All(ExistingMetrics.NvmlExtras(new GpuSensors(1, 1, 0), At, "x"), sample => Assert.Equal(MetricQuality.Unavailable, sample.Quality));
    }

    [Fact]
    public void EventLogSnapshotPublishesWheaTdrAndPerGameMetrics()
    {
        var game = new GameInstall("Counter-Strike 2", @"C:\Steam\cs2.exe", DiskMedia.Ssd);
        var pc = DiagnosticsTests.HealthyPc() with
        {
            CapturedAt = At,
            Deep = new DeepInfo(Events: new SystemEvents(30, 0, 4, 0, 0, 0, 2, 0, 3,
                [new GameCrashEvent(At.AddDays(-1), game.Path, "cs2.exe", 1000)], VideoLiveKernelReports: 2), Games: [game])
        };

        var samples = ExistingMetrics.Hardware(pc, "X64").Where(sample => sample.MetricId.StartsWith("HW-", StringComparison.Ordinal)).ToArray();

        Assert.Equal(4, samples.Single(sample => sample.MetricId == "HW-01").Value);
        Assert.Equal(2, samples.Single(sample => sample.MetricId == "HW-02" && sample.Dimension == "event-4101").Value);
        Assert.Equal(3, samples.Single(sample => sample.MetricId == "HW-02" && sample.Dimension == "live-kernel-report-files").Value);
        Assert.Equal(2, samples.Single(sample => sample.MetricId == "HW-02" && sample.Dimension == "video-watchdog-dump-files").Value);
        Assert.Equal(1, samples.Single(sample => sample.MetricId == "HW-03").Value);
        AssertOwned("event-log", samples);
    }

    [Fact]
    public void DisplayHardwareMetricsKeepRateDimensionsAndUnknownConnectionsUnavailable()
    {
        var pc = DiagnosticsTests.HealthyPc() with
        {
            CapturedAt = At,
            Displays = [new DisplayInfo("Panel", 2560, 1440, 144, 240, DisplayConnection.DisplayPort),
                new DisplayInfo("Unknown panel", 1920, 1080, 60, 0)]
        };

        var samples = ExistingMetrics.Hardware(pc, "X64").Where(sample => sample.MetricId is "DS-01" or "DS-04").ToArray();

        Assert.Equal(6, samples.Length);
        Assert.Equal(144, samples.Single(sample => sample.MetricId == "DS-01" && sample.Dimension == "Panel:current").Value);
        Assert.Equal(240, samples.Single(sample => sample.MetricId == "DS-01" && sample.Dimension == "Panel:maximum").Value);
        Assert.Equal("DisplayPort", samples.Single(sample => sample.MetricId == "DS-04" && sample.Dimension == "Panel").Text);
        Assert.Equal(MetricQuality.Unavailable, samples.Single(sample => sample.MetricId == "DS-01" && sample.Dimension == "Unknown panel:maximum").Quality);
        Assert.Equal(MetricQuality.Unavailable, samples.Single(sample => sample.MetricId == "DS-04" && sample.Dimension == "Unknown panel").Quality);
        AssertOwned("hardware", samples);
    }

    [Fact]
    public void F36HardwareSnapshotPublishesSystemAndStorageMetrics()
    {
        var pc = DiagnosticsTests.HealthyPc() with
        {
            CapturedAt = At,
            Deep = new DeepInfo(
                System: new SystemDiagnostics(45_000, 210, 2, 18, 12, true, false, 2, 3, true, true, 1),
                Storage: new StorageDiagnostics([new StorageDeviceHealth("NVMe", new PcieLink(4, 4, 3, 4), "stornvme")])),
        };

        var samples = ExistingMetrics.Hardware(pc, "X64").ToArray();

        Assert.Equal(3, samples.Single(sample => sample.MetricId == "DK-13").Value);
        Assert.Equal(4, samples.Single(sample => sample.MetricId == "DK-14").Value);
        Assert.Equal("stornvme", samples.Single(sample => sample.MetricId == "DK-16").Text);
        Assert.Equal(45_000, samples.Single(sample => sample.MetricId == "SY-04").Value);
        Assert.Equal(2, samples.Single(sample => sample.MetricId == "SY-21").Value);
        Assert.Equal(1, samples.Single(sample => sample.MetricId == "SY-22").Value);
        Assert.Equal(1, samples.Single(sample => sample.MetricId == "SY-23").Value);
        AssertOwned("cfgmgr-storage", samples.Where(sample => sample.MetricId is "DK-13" or "DK-14" or "DK-16").ToArray());
        AssertOwned("system-health", samples.Where(sample => sample.MetricId.StartsWith("SY-", StringComparison.Ordinal) &&
            sample.MetricId is not "SY-01" and not "SY-02" and not "SY-03" and not "SY-13" and not "SY-14" and not "SY-15" and
                not "SY-17" and not "SY-19" and not "SY-20" and not "SY-24" and not "SY-25" and not "SY-26" and not "SY-27").ToArray());
    }

    [Fact]
    public void MissingReadingsStayUnavailableInsteadOfZero()
    {
        var pc = DiagnosticsTests.HealthyPc() with { CapturedAt = At, Flags = new SystemFlags(null, null, null, null) };
        var samples = ExistingMetrics.Hardware(pc, "X64").ToArray();
        Assert.All(samples.Where(sample => sample.MetricId is "SY-14" or "SY-15" or "SY-17" or "SY-19" or "SY-20" or "SY-22" or "DK-15"),
            sample => Assert.Equal(MetricQuality.Unavailable, sample.Quality));
        var lost = new PingStats(10, 0, 0, 0, 0, 0);
        var ping = ExistingMetrics.Ping(lost, "1.1.1.1", At).ToArray();
        Assert.Null(ping.Single(sample => sample.MetricId == "NW-01").Value);
        Assert.Equal(100, ping.Single(sample => sample.MetricId == "NW-03").Value);
        Assert.Null(ExistingMetrics.Bufferbloat(lost, lost, At).Value);
        Assert.Null(ExistingMetrics.QuickBench(new QuickBenchResult(1, 1, 1, double.NaN), At).Value);
        Assert.Null(ExistingMetrics.Dns([new DnsResult("Atual", "192.168.0.1", double.PositiveInfinity, 3)], At).Single().Value);
    }

    [Fact]
    public void F44SystemTuningAndCaptureActivityPublishWithHonestSources()
    {
        var pc = DiagnosticsTests.HealthyPc() with
        {
            CapturedAt = At,
            Deep = new DeepInfo(System: new SystemDiagnostics(TimerResolutionMs: 0.5,
                MsiDevices: [new MsiDeviceSupport("GPU", true), new MsiDeviceSupport("NIC", false)],
                CoreParkingMinCoresAc: 100, CoreParkingMinCoresDc: 50, EcoQosProcesses: 2, EcoQosProcessesReadable: 12))
        };

        var system = ExistingMetrics.Hardware(pc, "X64").Where(sample => sample.MetricId is "SY-25" or "SY-26" or "SY-27").ToArray();
        var spikes = ExistingMetrics.CaptureAttributions(
            [new FrameSpikeAttribution(4, 1.2, 31, "updater", 12, 1_048_576),
             new FrameSpikeAttribution(9, 2.4, 45, null, null, null)], At).ToArray();

        Assert.Equal(0.5, system.Single(sample => sample.MetricId == "SY-25").Value);
        Assert.Equal(1, system.Single(sample => sample.MetricId == "SY-26" && sample.Dimension == "GPU").Value);
        Assert.Equal(0, system.Single(sample => sample.MetricId == "SY-26" && sample.Dimension == "NIC").Value);
        Assert.Contains(system, sample => sample.MetricId == "SY-27" && sample.Dimension == "core-parking" &&
            sample.Text!.Contains(Strings.T("metrics.coreParkingAc", 100)));
        Assert.Contains(system, sample => sample.MetricId == "SY-27" && sample.Dimension == "ecoqos" &&
            sample.Text!.Contains(Strings.T("metrics.ecoQosProcesses", 2, 12)));
        Assert.Contains(spikes, sample => sample.Dimension == "spike-5" && sample.Text!.Contains("updater"));
        Assert.Contains(spikes, sample => sample.Dimension == "spike-10" && sample.Text!.Contains(
            Strings.T("metrics.captureSpikeUnavailable", 45d.ToString("0.0", CultureInfo.GetCultureInfo(Strings.Language)))));
        AssertOwned("hardware", system);
        AssertOwned("process-activity", spikes);
    }

    [Theory]
    [InlineData(null, false, null)]
    [InlineData(null, true, 1)]
    [InlineData(false, false, 0)]
    [InlineData(true, null, 1)]
    public void UpdateStatusKeepsUnknownStateButPreservesKnownPendingChanges(bool? updates, bool? reboot, int? expected)
    {
        var pc = DiagnosticsTests.HealthyPc() with
        {
            Deep = new DeepInfo(System: new SystemDiagnostics(UpdatesPending: updates, RestartPending: reboot))
        };
        var sample = ExistingMetrics.Hardware(pc, "X64").Single(reading => reading.MetricId == "SY-22");

        Assert.Equal((double?)expected, sample.Value);
        Assert.Equal(expected.HasValue ? MetricQuality.Measured : MetricQuality.Unavailable, sample.Quality);
        Assert.Contains("local cache", sample.Source, StringComparison.Ordinal);
    }

    [Fact]
    public void ToolResultsPublishTheirRegisteredMetrics()
    {
        var ping = new PingStats(10, 9, 20, 15, 30, 2.5);
        var loaded = new PingStats(10, 10, 55, 40, 80, 6);
        AssertOwned("network", [.. ExistingMetrics.Ping(ping, "1.1.1.1", At), ExistingMetrics.Bufferbloat(ping, loaded, At),
            .. ExistingMetrics.Dns([new DnsResult("Cloudflare", "1.1.1.1", 12.5, 0)], At),
            .. ExistingMetrics.GameServers([("São Paulo", ping)], At)]);
        Assert.Equal(35, ExistingMetrics.Bufferbloat(ping, loaded, At).Value);
        var upload = NetworkAnalysis.Ping([120, 130]);
        var worst = ExistingMetrics.Bufferbloat(ping, loaded, At, upload);
        Assert.Equal(105, worst.Value);
        Assert.Contains("upload", worst.Source, StringComparison.Ordinal);
        Assert.Equal(35, ExistingMetrics.Bufferbloat(ping, loaded, At, NetworkAnalysis.Ping([null])).Value);
        Assert.Equal(10, ExistingMetrics.Ping(ping, "1.1.1.1", At).Single(sample => sample.MetricId == "NW-03").Value!.Value, 6);
        AssertOwned("input", [ExistingMetrics.Polling(new PollingResult(998, 97, 4000), At)]);
        AssertOwned("quick-bench", [ExistingMetrics.QuickBench(new QuickBenchResult(1, 1, 1, 3200), At)]);
        AssertOwned("quick-bench-extended", ExistingMetrics.QuickBenchStorage(
            new QuickBenchResult(1, 1, 1, 3200, 1800, 75_000, 60_000), At).ToArray());
        AssertOwned("startup", [ExistingMetrics.Startup(7, At)]);
        var report = new KernelLatencyReport(TimeSpan.FromSeconds(20), 100,
            [new DriverLatency("nvlddmkm.sys", null, 10, 2, 120, 15, 900)], [], []);
        AssertOwned("etw-kernel", ExistingMetrics.DriverLatency(report, At).ToArray());
    }

    [Fact]
    public void FramesPublishPresentMonMetricsIncludingStuttersPerMinute()
    {
        var frames = Enumerable.Repeat(new FrameSample(5, 4, 4.5, 20, 30), 1190)
            .Concat(Enumerable.Repeat(new FrameSample(40, 4, 4.5), 10)).ToArray();
        var stats = FrameAnalysis.Compute(frames);
        var samples = ExistingMetrics.Frames(stats, frames, At).ToArray();
        AssertOwned("presentmon", samples);
        Assert.DoesNotContain(samples, sample => sample.MetricId == "SH-01");
        var perMinute = samples.Single(sample => sample.MetricId == "FR-11").Value!.Value;
        Assert.Equal(60 * stats.Stutters / stats.DurationSeconds, perMinute, 6);
        Assert.Equal(2, samples.Count(sample => sample.MetricId == "FR-02"));
        Assert.DoesNotContain(samples, sample => sample.MetricId is "FR-07" or "LT-03");
    }

    [Fact]
    public void DisplayCaptureMetricsReportDominantModeAndOnlyExplicitMpoObservations()
    {
        var frames = Enumerable.Range(0, 12).Select(index => new FrameSample(8)
        {
            PresentMode = index < 9 ? "Hardware_Composed_Independent_Flip" : "Composed_Flip"
        }).ToArray();
        var samples = ExistingMetrics.Frames(FrameAnalysis.Compute(frames), frames, At).Where(sample => sample.MetricId is "DS-03" or "DS-05").ToArray();

        Assert.Equal("Hardware_Composed_Independent_Flip", samples.Single(sample => sample.MetricId == "DS-03").Text);
        Assert.Equal(75, samples.Single(sample => sample.MetricId == "DS-05").Value);
        AssertOwned("presentmon", samples);

        var noModes = Enumerable.Range(0, 12).Select(_ => new FrameSample(8)).ToArray();
        var unavailable = ExistingMetrics.Frames(FrameAnalysis.Compute(noModes), noModes, At)
            .Single(sample => sample.MetricId == "DS-05");
        Assert.Null(unavailable.Value);
        Assert.Equal(MetricQuality.Unavailable, unavailable.Quality);
    }

    [Fact]
    public void FrameInsightsPublishVariancePacingDistributionDropsQueueAndLatency()
    {
        var frames = Enumerable.Range(0, 120).Select(index => new FrameSample(index % 30 == 29 ? 20 : 7, 3, 4.5, 18, 24)
        {
            GpuLatencyMs = 4, GpuTimeMs = 5, DisplayLatencyMs = 11, Displayed = index % 40 != 0, AnimationErrorMs = 0.5,
            AllInputToPhotonMs = 22
        }).ToArray();
        var stats = FrameAnalysis.Compute(frames);
        var insights = FrameInsightAnalysis.Compute(frames);
        var samples = ExistingMetrics.Frames(stats, frames, At, insights).ToArray();
        AssertOwned("presentmon", samples);
        double Value(string id, string? dimension = null) => samples.Single(sample => sample.MetricId == id && sample.Dimension == dimension).Value!.Value;
        Assert.Equal(insights.FrameTimeStdDevMs, Value("FR-07", "stddev"));
        Assert.Equal(0.5, Value("FR-09", "animation-error"));
        Assert.Equal(["p50", "p90", "p95", "p99"], samples.Where(sample => sample.MetricId == "FR-10").Select(sample => sample.Dimension));
        Assert.Equal(3, Value("FR-12"));
        Assert.Equal(4, Value("FR-13"));
        Assert.Equal(3, Value("LT-03"), 9);
        Assert.Equal(5, Value("LT-04"), 9);
        Assert.Equal(1, Value("LT-05"), 9);
        Assert.Equal(11, Value("LT-06"), 9);
        Assert.Equal(22, Value("LT-02", "all-input"), 9);
    }

    private static void AssertOwned(string collector, IReadOnlyCollection<MetricSample> samples)
    {
        Assert.NotEmpty(samples);
        var catalog = MetricCatalog.LoadEmbedded();
        Assert.All(samples, sample =>
        {
            Assert.Contains(sample.MetricId, MetricCollectors.Published[collector]);
            Assert.Equal(collector, catalog.Find(sample.MetricId)!.Collector);
            Assert.False(string.IsNullOrWhiteSpace(sample.Source));
        });
    }

    private static string Resource()
    {
        using var stream = typeof(MetricCatalog).Assembly.GetManifestResourceStream("Data.metrics.json")!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
