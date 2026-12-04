using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Tests;

public sealed class F36DiagnosticsTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void HealthySnapshotWithNoNewReadingsStaysQuiet()
    {
        var findings = new List<Finding>();

        F36Diagnostics.Evaluate(DiagnosticsTests.HealthyPc(), [], findings);

        Assert.Empty(findings);
    }

    [Fact]
    public void NewSystemStorageAndLiveRulesFireFromTheirMeasurements()
    {
        var pc = DiagnosticsTests.HealthyPc() with
        {
            Deep = new DeepInfo(
                System: new SystemDiagnostics(61_000, UpdatesPending: true, RestartPending: true),
                Storage: new StorageDiagnostics([new StorageDeviceHealth("NVMe", new PcieLink(1, 4, 3, 4), null)])),
        };
        var samples = new[]
        {
            Sample("RM-14", 1, "A2"), Sample("RM-14", 2, "B2"),
            Sample("RM-17", 100_001), Sample("RM-18", 11),
            Sample("GP-12", 1, "GPU"), Sample("GP-01", 90, "GPU"), Sample("GP-05", 80, "GPU"),
            Sample("CP-05", 90), Sample("CP-04", 50), Sample("CP-14", 80), Sample("LT-10", 6),
            Sample("SY-23", 1), Sample("SY-04", 61_000), Sample("SY-21", 0), Sample("SY-22", 1),
            Sample("GP-13", 10, "GPU"), Sample("GP-14", 8, "GPU"), Sample("DK-08", 2)
        };
        var findings = new List<Finding>();

        F36Diagnostics.Evaluate(pc, samples, findings);

        Assert.Equal(
            ["nvme-link-reduced", "storage-driver-missing", "ram-rank-mixed", "page-faults-high", "hard-faults-high",
                "gpu-power-headroom", "e-core-bound", "cstate-latency", "device-errors", "boot-slow", "firewall-off",
                "updates-pending", "restart-pending", "vram-over-budget", "disk-queue-high"],
            findings.Select(finding => finding.Id));
        Assert.All(findings, finding =>
        {
            Assert.False(string.IsNullOrWhiteSpace(finding.Title));
            Assert.False(string.IsNullOrWhiteSpace(finding.Recommendation));
            Assert.False(string.IsNullOrWhiteSpace(finding.Source));
        });
    }

    [Fact]
    public void CategoryOfPlacesNewRulesInTheExpectedBuckets()
    {
        Assert.Equal(FindingCategory.Storage, Diagnostics.CategoryOf("nvme-link-reduced"));
        Assert.Equal(FindingCategory.Memory, Diagnostics.CategoryOf("hard-faults-high"));
        Assert.Equal(FindingCategory.Graphics, Diagnostics.CategoryOf("vram-over-budget"));
        Assert.Equal(FindingCategory.Power, Diagnostics.CategoryOf("cstate-latency"));
        Assert.Equal(FindingCategory.Windows, Diagnostics.CategoryOf("boot-slow"));
    }

    private static MetricSample Sample(string id, double value, string? dimension = null) =>
        new(id, At, value, "test", Dimension: dimension);
}
