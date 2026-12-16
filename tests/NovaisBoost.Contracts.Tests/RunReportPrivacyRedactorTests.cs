using NovaisBoost.Core;

namespace NovaisBoost.Contracts.Tests;

public sealed class RunReportPrivacyRedactorTests
{
    [Fact]
    public void RedactsPathsAssignmentsSerialsNetworkAddressesEmailsAndPrivateValues()
    {
        const string text = "MachineName=HOST-ALICE " +
            "username='alice' Computer Name=HOST-ALICE Serial Number: CPU-SECRET-1234 " +
            "MAC 00:11:22:33:44:55 dotted 0011.2233.4455 IPv4 192.168.1.55 IPv6 2001:db8::1 " +
            "invalid IPv6 dead:beef:cafe alice@example.test";

        var redacted = RunReportPrivacyRedactor.RedactText(text, "[private]", ["alice", "ALICE", ""]);

        Assert.DoesNotContain("alice", redacted, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("HOST-ALICE", redacted, StringComparison.Ordinal);
        Assert.DoesNotContain("CPU-SECRET-1234", redacted, StringComparison.Ordinal);
        Assert.DoesNotContain("00:11:22:33:44:55", redacted, StringComparison.Ordinal);
        Assert.DoesNotContain("0011.2233.4455", redacted, StringComparison.Ordinal);
        Assert.DoesNotContain("192.168.1.55", redacted, StringComparison.Ordinal);
        Assert.DoesNotContain("2001:db8::1", redacted, StringComparison.Ordinal);
        Assert.Contains("dead:beef:cafe", redacted, StringComparison.Ordinal);
        Assert.Contains("[private]", redacted, StringComparison.Ordinal);
        Assert.Equal("[private]", RunReportPrivacyRedactor.RedactText(@"C:\Users\alice\secret.txt", "[private]"));
        Assert.Equal("[private]", RunReportPrivacyRedactor.RedactText("/home/alice/private.log", "[private]"));
    }

    [Fact]
    public void KeepsPublicProductNameButRedactsTheSameValueElsewhere()
    {
        var redacted = RunReportPrivacyRedactor.RedactText(
            "NOVAIS boost and NOVAIS PC", "[private]", ["NOVAIS"]);

        Assert.Equal("NOVAIS boost and [private] PC", redacted);
    }

    [Fact]
    public void RedactsReportStringsRecursivelyAndPreservesNonStringValues()
    {
        var report = Report() with
        {
            HardwareAndSystem = Report().HardwareAndSystem with
            {
                Cpu = "MachineName=secret-host",
                Gpus = [new("GPU alice@example.test", "1.0")],
                StorageDevices = [@"C:\Users\alice\private.bin"]
            },
            ErrorsAndWarnings = new([new("stage", "Contact alice@example.test")], ["IP 192.168.1.55"], []),
            TesterOpinion = new(5, "alice says NOVAIS boost is fast")
        };

        var redacted = RunReportPrivacyRedactor.Redact(report, "[removed]", ["alice", "secret-host"]);

        Assert.Equal(5, redacted.TesterOpinion.Rating);
        Assert.DoesNotContain("alice", RunReportJson.Serialize(redacted), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("192.168.1.55", RunReportJson.Serialize(redacted), StringComparison.Ordinal);
        Assert.Contains("NOVAIS boost", RunReportJson.Serialize(redacted), StringComparison.Ordinal);
        Assert.Equal(report.Identification.InstallationId, redacted.Identification.InstallationId);
    }

    [Fact]
    public void InvalidArgumentsAreRejectedAndEmptyPrivateValuesAreIgnored()
    {
        Assert.Throws<ArgumentNullException>(() => RunReportPrivacyRedactor.Redact(null!, "x"));
        Assert.Throws<ArgumentException>(() => RunReportPrivacyRedactor.Redact(Report(), " "));
        Assert.Throws<ArgumentNullException>(() => RunReportPrivacyRedactor.RedactText(null!, "x"));
        Assert.Throws<ArgumentException>(() => RunReportPrivacyRedactor.RedactText("text", " "));
        Assert.Equal("ordinary text", RunReportPrivacyRedactor.RedactText("ordinary text", "[x]", null));
        Assert.Equal("ordinary text", RunReportPrivacyRedactor.RedactText("ordinary text", "[x]", ["", " "]));
    }

    private static RunReport Report() => new()
    {
        Identification = new("PC beta", Guid.NewGuid(), "1.2.3", DateTimeOffset.UtcNow,
            TimeSpan.FromSeconds(1), RunReportMode.Simulation, null, null, null),
        HardwareAndSystem = new(null, [], null, null, null, null, [], [], null, null, null, null, null, null, []),
        DiagnosisBefore = new(null, [], [], [], [], []),
        Plan = new([], []),
        Protection = new(null, null, null, null),
        TweakResults = [],
        Repairs = new([]),
        DiagnosisAfter = new(null, [], [], [], [], []),
        Measurement = new(null),
        ErrorsAndWarnings = new([], [], []),
        TesterOpinion = new(null, null),
        Consent = new(true, [], null, null)
    };
}
