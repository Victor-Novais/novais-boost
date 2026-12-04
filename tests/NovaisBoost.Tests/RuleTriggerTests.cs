using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class RuleTriggerTests
{
    [Theory]
    [InlineData(0, 0, "")]
    [InlineData(1, 1, "packet-loss")]
    [InlineData(3, 2, "packet-loss")]
    public void PacketLossRuleFiresOnlyWhenPacketsAreLost(int received, int unused, string rule)
    {
        _ = unused;
        var ping = new PingStats(10, 10 - received, 20, 18, 30, 1);
        Assert.Equal(rule != "" || received > 0, NetworkAnalysis.Evaluate(ping, "A").Any(item => item.Id == "packet-loss"));
    }

    [Fact]
    public void JitterRuleFiresFromFiveMillisecondsAndIsCriticalFromFifteen()
    {
        PingStats Ping(double jitter) => new(10, 10, 20, 18, 30, jitter);
        Assert.DoesNotContain(NetworkAnalysis.Evaluate(Ping(4.9), "A"), item => item.Id == "jitter");
        Assert.Equal(Severity.Warning, Assert.Single(NetworkAnalysis.Evaluate(Ping(5), "A"), item => item.Id == "jitter").Severity);
        Assert.Equal(Severity.Critical, Assert.Single(NetworkAnalysis.Evaluate(Ping(15), "A"), item => item.Id == "jitter").Severity);
    }

    [Theory]
    [InlineData(84.9, false)]
    [InlineData(85, true)]
    public void ThermalThrottlingRuleFiresFromEightyFiveDegrees(double celsius, bool fires)
    {
        var pc = DiagnosticsTests.HealthyPc();
        pc = pc with { Deep = (pc.Deep ?? new DeepInfo()) with { Notebook = new NotebookDiagnostics(default, Thermal: new ThermalStatus(celsius, null, "ACPI")) } };
        Assert.Equal(fires, Diagnostics.Evaluate(pc, DiagnosticsTests.Today).Findings.Any(item => item.Id == "thermal-throttling"));
    }
}
