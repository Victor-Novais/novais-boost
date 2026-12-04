using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class DoctorTests
{
    [Fact]
    public void DoctorAndDiagnosticsAgreeOnOptimizerTraces()
    {
        var traces = OptimizerTraces.Collect(DataCatalog.Optimizers(), ["Razer Cortex 11"], ["ProcessGovernor"],
            [new(Guid.NewGuid(), "SilvaBoostFps - Ultimate Performance"), new(PowerPlanInfo.Balanced, "SilvaBoostFps")],
            [new("USB", 4, 1), new("Default", 0, null)], [Repairs.All("26200")[0]]);
        Assert.Equal(5, traces.Select(trace => trace.Kind).Distinct().Count());
        Assert.Single(traces, trace => trace.Kind == OptimizerTraceKind.PowerPlan);
        var pc = DiagnosticsTests.HealthyPc() with { Deep = new DeepInfo(OptimizerTraces: traces) };
        var finding = Assert.Single(Diagnostics.Evaluate(pc, DiagnosticsTests.Today).Findings, finding => finding.Id == "other-optimizers");
        var doctor = Doctor.Evaluate(Ready() with { OptimizerTraces = traces }, "test");
        Assert.Contains("SilvaBoostFps", finding.Title);
        Assert.Contains(Assert.Single(doctor.Checks, check => check.Id == "optimizers").Detail, finding.Title);
    }

    [Fact]
    public void OptimizerSummaryNamesOptimizersAndCountsAnonymousTraces()
    {
        var traces = OptimizerTraces.Collect(DataCatalog.Optimizers(), [], [],
            [new(Guid.NewGuid(), "SilvaBoostFps - Ultimate Performance")],
            [new("Controlador AHCI SATA Padrão", 4, 1), new("Controlador Padrão NVM Express", 4, 1)], Repairs.All("26200").Take(2));
        var summary = OptimizerTraces.Describe(traces);
        Assert.StartsWith("SilvaBoostFps · ", summary);
        Assert.DoesNotContain("Controlador", summary);
        Assert.Matches(@"em 2 dispositivo\(s\)|on 2 device\(s\)", summary);
        Assert.Matches(@"2 alteração\(ões\) reconhecida\(s\)|2 change\(s\) recognized", summary);
        foreach (var repair in Repairs.All("26200").Take(2))
            Assert.DoesNotContain(repair.Name, summary);
    }

    [Fact]
    public void DoctorSaysOnlyThirdPartyAntivirusIsListed()
    {
        var check = Assert.Single(Doctor.Evaluate(Ready(), "test").Checks, check => check.Id == "antivirus");
        Assert.Equal(DoctorStatus.Green, check.Status);
        Assert.Matches("terceiros|third-party", check.Detail);
    }

    [Fact]
    public void HealthScoreDiffIgnoresDetailOnlyDrift()
    {
        static DiagnosticHistoryEntry Entry(string title, string detail) =>
            new(DateTimeOffset.UnixEpoch, 54, [new HistoricalFinding("system-disk-space", title, Severity.Warning, detail)]);
        var drift = HealthScoreDiff.Compare(Entry("C: com 13% livre", "119 GB livres"), Entry("C: com 13% livre", "117 GB livres"));
        Assert.Empty(drift.Changed);
        Assert.Empty(drift.Added);
        Assert.Empty(drift.Removed);
        var real = HealthScoreDiff.Compare(Entry("C: com 13% livre", "119 GB livres"), Entry("C: com 9% livre", "80 GB livres"));
        Assert.Equal("C: com 9% livre", Assert.Single(real.Changed).After.Title);
    }

    private static DoctorInput Ready() => new(new DoctorWindows("Windows 11 Pro", "25H2", "Professional", 26200, 1),
        "X64", true, [new("Win32_PhysicalMemory", 8, true)], true, false, true, true, false, PresentMonTool.Sha256, true,
        [new("C:", Doctor.MinimumFreeBytes)], [], false, false, [], new MemoryStats(4096, 8192));

    [Fact]
    public void LegacyPerformanceProviderAndUnavailableListsAreWarnings()
    {
        var input = Ready() with { Wmi = [new(Doctor.PerfMemoryClass, 5000, false, "timeout")], MemoryLists = null };
        var report = Doctor.Evaluate(input, "test");
        Assert.Equal(DoctorStatus.Yellow, report.Checks.Single(check => check.Id == "memoryLists").Status);
        var wmi = report.Checks.Single(check => check.Id == "wmi." + Doctor.PerfMemoryClass);
        Assert.Equal(DoctorStatus.Yellow, wmi.Status);
        Assert.Contains("lodctr /R", wmi.Detail);
    }

    [Fact]
    public void HealthyInstallationAndMissingNonApplicableGpuApiAreGreen()
    {
        var report = Doctor.Evaluate(Ready(), "1.0.0");
        Assert.Equal("1.0.0", report.AppVersion);
        Assert.All(report.Checks, check => Assert.Equal(DoctorStatus.Green, check.Status));
    }

    [Fact]
    public void UnsupportedPlatformChecksumMismatchAndWmiFailureAreRed()
    {
        var input = Ready() with { Architecture = "X86", Windows = Ready().Windows with { Build = 18363 },
            PresentMonSha256 = "mismatch", Wmi = [new("Win32_PhysicalMemory", 5000, false, "timeout")], Disks = [new("C:", Doctor.MinimumFreeBytes - 1)] };
        var report = Doctor.Evaluate(input, "test");
        Assert.Equal(new[] { "windows", "architecture", "wmi.Win32_PhysicalMemory", "presentmon", "disk.C:" },
            report.Checks.Where(check => check.Status == DoctorStatus.Red).Select(check => check.Id));
    }

    [Fact]
    public void Windows10LastReleaseAndArm64AreYellowNotRed()
    {
        var report = Doctor.Evaluate(Ready() with { Architecture = "Arm64", Windows = Ready().Windows with { Build = 19045 } }, "test");
        Assert.Equal(DoctorStatus.Yellow, report.Checks.Single(check => check.Id == "windows").Status);
        var architecture = report.Checks.Single(check => check.Id == "architecture");
        Assert.Equal(DoctorStatus.Yellow, architecture.Status);
        Assert.Contains("NVML", architecture.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void UnavailableOrConflictingDependenciesAreYellow()
    {
        var input = Ready() with { IsAdmin = false, Wmi = [new("Win32_PhysicalMemory", 2000, true)], Nvml = false,
            PresentMonExists = false, Disks = [new("C:", null)], Antivirus = ["Example AV"], Domain = true, Mdm = null, Optimizers = ["Example"] };
        var report = Doctor.Evaluate(input, "test");
        Assert.DoesNotContain(report.Checks, check => check.Status == DoctorStatus.Red);
        Assert.Equal(new[] { "admin", "wmi.Win32_PhysicalMemory", "nvml", "presentmon", "disk.C:", "antivirus", "domain", "mdm", "optimizers" },
            report.Checks.Where(check => check.Status == DoctorStatus.Yellow).Select(check => check.Id));
    }
}
