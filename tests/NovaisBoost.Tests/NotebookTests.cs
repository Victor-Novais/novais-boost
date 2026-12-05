using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class NotebookTests
{
    [Theory]
    [InlineData(FormFactor.Desktop, false, true)]
    [InlineData(FormFactor.Laptop, false, true)]
    [InlineData(FormFactor.Laptop, true, false)]
    [InlineData(FormFactor.Unknown, false, false)]
    public void LaptopAcOnlyBlocksOnlyAnUnconfirmedOrBatteryNotebook(FormFactor form, bool battery, bool allowed)
    {
        var pc = Snapshot(form, battery);
        Assert.Equal(allowed, Compatibility.Check(new TweakCompatibility(["laptop-ac-only"], []), pc) is null);
    }

    [Fact]
    public void BatteryWearIsClampedAndMissingCapacityStaysUnknown()
    {
        Assert.Equal(25, BatteryHealth.Wear(80_000, 60_000));
        Assert.Equal(0, BatteryHealth.Wear(80_000, 90_000));
        Assert.Null(BatteryHealth.Wear(null, 60_000));
    }

    [Fact]
    public void HybridGraphicsExplainsIntegratedInternalPanel()
    {
        var graphics = new HybridGraphicsInfo(true, true, InternalDisplayPath.Integrated, "fixture");
        Assert.Equal(Strings.T("legacy.d09aa17bc7aec88c"), NotebookRules.GraphicsAdvice(graphics));
    }

    [Fact]
    public void DiagnosticReportsBatteryWearAndMuxPath()
    {
        var pc = Snapshot(FormFactor.Laptop, true) with
        {
            Gpus = [new GpuInfo("AMD Radeon(TM) Graphics", null, null, null, null), new GpuInfo("NVIDIA GeForce RTX 4060 Laptop GPU", null, null, null, null)],
            Deep = new DeepInfo(Notebook: new NotebookDiagnostics(PowerSource.Battery,
                new BatteryHealth(1, 50, 30, 80_000, 50_000, 400, 37.5),
                new HybridGraphicsInfo(true, true, InternalDisplayPath.Integrated, "fixture")))
        };
        var report = Diagnostics.Evaluate(pc, new DateOnly(2026, 12, 3));
        Assert.Contains(report.Findings, finding => finding.Id == "battery-wear");
        Assert.Contains(report.Findings, finding => finding.Id == "mux-integrated");
    }

    private static HardwareSnapshot Snapshot(FormFactor form, bool battery) => new(
        DateTimeOffset.UnixEpoch, new OsInfo("Windows 11 Pro", "26200", "25H2", TimeSpan.Zero, form, battery),
        new CpuInfo("AMD Ryzen 7 7840HS", "AuthenticAMD", 8, 16, 5000),
        [new GpuInfo("AMD Radeon(TM) Graphics", null, null, null, null)], null, null, [], [], [], [], null,
        new SystemFlags(null, null, null, null), [], []);
}
