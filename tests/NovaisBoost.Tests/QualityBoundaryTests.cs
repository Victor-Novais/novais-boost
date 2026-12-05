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
            LocalizedAssert.Equal("Pouca memória livre para jogos.", "Little free memory for games.", finding.Detail);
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
    [InlineData(FindingCategory.Stability, "whea-fatal,whea-corrected,crashes,game-crash,psu-undersized,gpu-tdr,microcode-outdated,microcode-update")]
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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GraphicsFindingsExplainLinkWidthForTheDetectedFormFactor(bool laptop)
    {
        var pc = DiagnosticsTests.HealthyPc();
        var graphics = pc.Gpus[0] with { DriverDate = DiagnosticsTests.Today.AddDays(-181), DriverVersion = "123.45",
            ResizableBar = false, Pcie = new PcieLink(4, 16, 3, 4) };
        pc = pc with { Gpus = [graphics], Os = pc.Os with { FormFactor = laptop ? FormFactor.Laptop : FormFactor.Desktop } };
        var findings = Evaluate(pc).Findings;
        var width = Assert.Single(findings, item => item.Id == "gpu-pcie-width");
        Assert.Equal(laptop ? Severity.Info : Severity.Critical, width.Severity);
        Assert.Contains("PCIe x4", width.Title);
        Assert.Contains(graphics.Name, width.Detail);
        if (laptop)
        {
            LocalizedAssert.Contains("fabricante", "manufacturer", width.Detail);
            LocalizedAssert.Contains("fábrica", "designed", width.Recommendation);
        }
        else
        {
            Assert.Contains("riser", width.Detail);
            Assert.Contains("x16", width.Recommendation);
        }
        Assert.DoesNotContain(findings, item => item.Id == "gpu-pcie-gen");
        Assert.Contains("123.45", Assert.Single(findings, item => item.Id == "gpu-driver-age").Detail);
        Assert.Contains("Resizable BAR", Assert.Single(findings, item => item.Id == "resizable-bar").Recommendation);
        AssertComplete(findings);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void StorageAdviceReflectsWhetherThereIsAnotherDriveAvailable(bool ssd)
    {
        var pc = DiagnosticsTests.HealthyPc();
        var hdd = new DiskInfo("HDD de teste", DiskMedia.Hdd, "SATA", DiskHealth.Warning, 500 * Gib, true);
        pc = pc with { Disks = ssd ? [hdd, pc.Disks[0] with { IsSystem = false }] : [hdd],
            Volumes = [new("D:", 500 * Gib, 250 * Gib, true, DiskMedia.Hdd)],
            Deep = new DeepInfo(TrimEnabled: false, Games: [new("Jogo de teste", @"D:\game", DiskMedia.Hdd)],
                Pagefile: new PagefileInfo(false, [new(@"D:\pagefile.sys", 1024)])) };
        var findings = Evaluate(pc).Findings;
        var game = Assert.Single(findings, item => item.Id == "game-on-hdd");
        Assert.Contains("Jogo de teste", game.Title);
        if (ssd)
            Assert.Contains("launcher", game.Recommendation);
        else
            LocalizedAssert.Contains("Instale um SSD", "Install an NVMe SSD", game.Recommendation);
        LocalizedAssert.Contains("backup", "Back up", Assert.Single(findings, item => item.Id == "disk-health").Recommendation);
        LocalizedAssert.Contains("carregamentos", "load times", Assert.Single(findings, item => item.Id == "system-hdd").Detail);
        Assert.Equal(ssd, findings.Any(item => item.Id == "pagefile-hdd"));
        Assert.Equal(ssd, findings.Any(item => item.Id == "trim-off"));
        AssertComplete(findings);
    }

    [Fact]
    public void LaptopPowerAndWindowsFindingsGiveSeparateActions()
    {
        var pc = DiagnosticsTests.HealthyPc();
        pc = pc with
        {
            PowerPlan = new PowerPlanInfo(PowerPlanInfo.Balanced, "Equilibrado [teste]"),
            Os = pc.Os with { FormFactor = FormFactor.Laptop, OnBattery = true, Uptime = TimeSpan.FromDays(8) },
            Board = pc.Board! with { BiosDate = DiagnosticsTests.Today.AddDays(-731) },
            Flags = new SystemFlags(false, true, true, true)
        };
        var findings = Evaluate(pc).Findings;
        Assert.Equal(Strings.T("legacy.7518c9d2d4faed9b"), Assert.Single(findings, item => item.Id == "on-battery").Recommendation);
        Assert.Contains("Equilibrado [teste]", Assert.Single(findings, item => item.Id == "power-plan").Title);
        Assert.Contains("11/2024", Assert.Single(findings, item => item.Id == "bios-age").Title);
        Assert.Equal(Strings.T("legacy.e96dc67866b4e24d", 8), Assert.Single(findings, item => item.Id == "uptime").Title);
        Assert.Equal(Strings.T("legacy.4c0f94855a40ecce"), Assert.Single(findings, item => item.Id == "game-mode").Detail);
        Assert.Equal(Strings.T("legacy.7670b97204b5ab0c"), Assert.Single(findings, item => item.Id == "memory-integrity").Recommendation);
        Assert.Equal(Strings.T("legacy.c7464c989d4c2a80"), Assert.Single(findings, item => item.Id == "fast-startup").Detail);
        AssertComplete(findings);

        var saver = Evaluate(pc with { PowerPlan = new(PowerPlanInfo.PowerSaver, "Economia") }).Findings;
        Assert.Equal(Severity.Critical, Assert.Single(saver, item => item.Id == "power-plan").Severity);
        AssertComplete(saver);
    }

    [Fact]
    public void MemoryMissingSpeedAndHeavyVmHaveActionableEvidence()
    {
        var pc = DiagnosticsTests.HealthyPc();
        var memory = pc.Memory! with { NonPagedPoolBytes = 2 * Gib, Modules = [] };
        var findings = Evaluate(pc with { Memory = memory, TopProcesses =
            [new("vmmem-small", 0, 3 * Gib), new("VmmemWSL", 0, 4 * Gib), new("other", 0, 5 * Gib)] }).Findings;
        Assert.Equal(["memory-unreadable", "wsl-vm"], findings.Select(item => item.Id));
        Assert.Contains("SMBIOS", Assert.Single(findings, item => item.Id == "memory-unreadable").Source);
        Assert.Contains("4 GB", Assert.Single(findings, item => item.Id == "wsl-vm").Title);
        AssertComplete(findings);

        var original = pc.Memory!.Modules[0];
        findings = Evaluate(pc with { Memory = memory with { NonPagedPoolBytes = 2 * Gib + 1,
            Modules = [original with { Kind = MemoryKind.Ddr4, RatedMts = 0, ConfiguredMts = 2666, PartNumber = " TEST-KIT " }, pc.Memory.Modules[1]] } }).Findings;
        var profile = Assert.Single(findings, item => item.Id == "xmp-expo-likely");
        Assert.Contains("DDR4", profile.Title);
        Assert.Contains("(TEST-KIT)", profile.Recommendation);
        Assert.Contains(findings, item => item.Id == "nonpaged-pool");
        AssertComplete(findings);
    }

    [Fact]
    public void DisplayAndNetworkingFindingsIgnoreUnknownOrDisconnectedReadings()
    {
        var pc = DiagnosticsTests.HealthyPc();
        var displays = new DisplayInfo[] { new("Ativo", 1920, 1080, 110, 120, DisplayConnection.Hdmi), new("Desligado", 1920, 1080, 1, 144) };
        var slowEthernet = new NetworkInfo("Cabo de teste", true, true, 100_000_000);
        var wifi = new NetworkInfo("Wi-Fi de teste", false, true, 500_000_000);
        var findings = Evaluate(pc with { Displays = displays, Deep = new DeepInfo(WindowedVrr: false), Networks =
            [wifi, slowEthernet, new("sem link", true, true, 0), new("cabo gigabit", true, true, 1_000_000_000), new("fora", true, false, 500_000_000)] }).Findings;
        Assert.DoesNotContain(findings, item => item.Id == "wifi");
        Assert.Contains("100 Mbps", Assert.Single(findings, item => item.Id == "link-speed").Title);
        Assert.Contains(slowEthernet.Name, Assert.Single(findings, item => item.Id == "link-speed").Detail);
        Assert.Contains("110 Hz", Assert.Single(findings, item => item.Id == "refresh-rate").Title);
        var hdmiAdvice = Assert.Single(findings, item => item.Id == "display-hdmi").Recommendation;
        LocalizedAssert.Contains("especificações", "specifications", hdmiAdvice);
        LocalizedAssert.Contains("cabo", "cable", hdmiAdvice);
        AssertComplete(findings);
        Assert.DoesNotContain(Evaluate(pc with { Networks = [] }).Findings, item => item.Id == "wifi");
        AssertComplete(Evaluate(pc with { Networks = [wifi] }).Findings);
    }

    [Theory]
    [InlineData(0x12A, "microcode-outdated", Severity.Critical, "mínimo 0x12B")]
    [InlineData(0x12B, "microcode-update", Severity.Warning, "recomendado 0x12F")]
    public void IntelMicrocodeDistinguishesMandatoryAndRecommendedRevisions(uint revision, string id, Severity severity, string expected)
    {
        var pc = DiagnosticsTests.HealthyPc();
        var finding = Assert.Single(Evaluate(pc with { Cpu = new CpuInfo("Intel Core i9-14900K", "GenuineIntel", 24, 32, 3200),
            Deep = new DeepInfo(MicrocodeRevision: revision) }).Findings);
        Assert.Equal((id, severity), (finding.Id, finding.Severity));
        Assert.Contains(expected, finding.Title);
        Assert.Contains("Intel Default Settings", finding.Recommendation);
        AssertComplete([finding]);
    }

    [Fact]
    public void PresetReviewIdentifiesTheAccountAndOnlyListsChangesThatCanBeApplied()
    {
        var file = new PresetFile("video.cfg", ConfigFormat.Cfg,
            [new(null, "fps_max", GamePresets.FrameCapToken, "limite de quadros"), new(null, "vsync", "0", "sincronização desligada")]);
        var preset = new GamePreset("sample", "Jogo teste", ["test-game"], true, TweakEvidence.Documented,
            null, "2026-12-03", [], "Notas de teste", [file]);
        ResolvedPresetFile[] accounts = [new(file, "shared.cfg"), new(file, "account.cfg", "1000")];
        var withCap = GamePresets.Build(preset, accounts, 141);
        Assert.Equal(["game-sample-1", "game-sample-2"], withCap.Select(item => item.Id));
        Assert.Equal("Jogo teste: preset competitivo", withCap[0].Name);
        Assert.Equal("Jogo teste: preset competitivo (conta 1000)", withCap[1].Name);
        Assert.Contains("limite de quadros (141 FPS); sincronização desligada", withCap[1].Description);
        Assert.Contains("account.cfg", withCap[1].Description);
        Assert.False(withCap[1].RequiresReboot);
        Assert.Equal(["141.000000", "0"], withCap[1].Actions.Cast<ConfigFileAction>().Select(action => action.Value));
        var uncapped = Assert.Single(GamePresets.Build(preset, [accounts[0]], null));
        Assert.Contains("sincronização desligada", uncapped.Description);
        Assert.DoesNotContain("limite de quadros", uncapped.Description);
        Assert.Single(uncapped.Actions);
    }

    [Fact]
    public void BenchmarkKeepsLegacyRoundsAndReportsWhichSideIsIncomplete()
    {
        var round = FrameAnalysis.Compute(Enumerable.Repeat(10d, 10).ToArray());
        var legacy = round with { OnePercentLowPercentileFps = null, PointOnePercentLowPercentileFps = null };
        FrameStats[] before = [round, round, round];
        FrameStats[] after = [round, round, legacy];
        var result = BenchmarkSession.Evaluate(before, after, seed: 1);
        Assert.Equal(4, result.Metrics.Count);
        Assert.Equal(Verdict.WithinNoise, result.Overall);
        Assert.Contains("\"antes\"", Assert.Throws<ArgumentException>(() => BenchmarkSession.Evaluate([], after)).Message);
        Assert.Contains("\"depois\"", Assert.Throws<ArgumentException>(() => BenchmarkSession.Evaluate(before, [])).Message);
        LocalizedAssert.Contains("pelo menos uma rodada", "at least one round", Assert.Throws<ArgumentException>(() =>
            BenchmarkSession.Compare(BenchmarkMetric.AverageFps, [100.0], [], new Random(1))).Message);
    }

    [Fact]
    public void StuttersAtTheUpperBoundOfEachClassStayInThatClass()
    {
        double[] frames = [.. Enumerable.Repeat(5d, 12), 13, 19.5, 26, 26.01, -1, double.NaN, double.PositiveInfinity];
        var result = FrameAnalysis.Compute(frames);
        Assert.Equal(16, result.Frames);
        Assert.Equal(new StutterCounts(1, 1, 1, 13), result.StutterBreakdown);
        LocalizedAssert.Contains("Poucos quadros capturados", "Too few frames were captured", Assert.Throws<InvalidDataException>(() => FrameAnalysis.Compute([1d, 3d])).Message);
        Assert.Throws<ArgumentOutOfRangeException>(() => FrameAnalysis.Compute(frames, double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => FrameAnalysis.Compute(frames, -1));
    }

    private static void AssertComplete(IEnumerable<Finding> findings)
    {
        Assert.All(findings, finding =>
        {
            Assert.NotEmpty(finding.Title);
            Assert.NotEmpty(finding.Detail);
            Assert.NotEmpty(finding.Recommendation);
        });
    }

    private static DiagnosticReport Evaluate(HardwareSnapshot snapshot) => Diagnostics.Evaluate(snapshot, DiagnosticsTests.Today);
}
