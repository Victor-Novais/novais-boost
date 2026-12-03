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
        var input = Ready() with { Architecture = "Arm64", Windows = Ready().Windows with { Build = 19045 },
            PresentMonSha256 = "mismatch", Wmi = [new("Win32_PhysicalMemory", 5000, false, "timeout")], Disks = [new("C:", Doctor.MinimumFreeBytes - 1)] };
        var report = Doctor.Evaluate(input, "test");
        Assert.Equal(new[] { "windows", "architecture", "wmi.Win32_PhysicalMemory", "presentmon", "disk.C:" },
            report.Checks.Where(check => check.Status == DoctorStatus.Red).Select(check => check.Id));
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
