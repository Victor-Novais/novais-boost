using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class RunReportTests
{
    [Fact]
    public void JsonSnapshotContainsTheTwelveSectionsInPlanOrder()
    {
        var actual = RunReportJson.Serialize(Sample());
        var expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "run-report.json"));

        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), JsonNode.Parse(actual)));
        using var document = JsonDocument.Parse(actual);
        Assert.Equal(
            ["schemaVersion", "identification", "hardwareAndSystem", "diagnosisBefore", "plan", "protection", "tweakResults", "repairs", "diagnosisAfter", "measurement", "errorsAndWarnings", "testerOpinion", "consent"],
            document.RootElement.EnumerateObject().Select(property => property.Name));
    }

    [Fact]
    public void PrivacyRedactorRemovesSensitiveTextFromEveryReportSection()
    {
        var report = Sample();
        report = report with
        {
            Identification = report.Identification with { PcName = "Gaming PC MachineName=ALICE-DESKTOP username=alice" },
            HardwareAndSystem = report.HardwareAndSystem with
            {
                Cpu = "CPU Serial Number: CPU-SECRET-7788",
                Gpus = [new("GPU MAC 00:11:22:33:44:55", "1.2.3")],
                StorageDevices = [@"C:\Users\alice\Documents\secret.ini"]
            },
            DiagnosisBefore = report.DiagnosisBefore with
            {
                Problems = [new("network", "Network", "IP 192.168.1.55 and IPv6 2001:db8::1", "Contact alice@example.com", Severity.Warning)]
            },
            Plan = report.Plan with
            {
                Excluded = [new("excluded", "Example", TweakOutcomeReason.Hardware, "Contact alice@example.com.")]
            },
            Protection = report.Protection with { RestorePointSkipReason = "MachineName=ALICE-DESKTOP" },
            TweakResults = [new("Example", new("example", TweakOutcomeStatus.Failed,
                Values: [new("target", "00-11-22-33-44-55", "safe", "Adapter 0011.2233.4455", false)]), false)],
            Repairs = new([new("repair-example", "Example", "failed", "Serial Number: REPAIR-SECRET-1234")]),
            DiagnosisAfter = report.DiagnosisAfter with
            {
                NewProblems = [new("network", "Network", "IP 192.168.1.55", "MAC 00:11:22:33:44:55", Severity.Warning)]
            },
            Measurement = new(null, report.Measurement.AbTest! with { Game = "CS2 alice@example.com" }),
            ErrorsAndWarnings = report.ErrorsAndWarnings with
            {
                Errors = [new("apply", @"Could not read C:\Users\alice\Documents\secret.ini", "IOException")]
            },
            TesterOpinion = new(2, "ALICE-DESKTOP, user alice"),
            Consent = report.Consent with { DataSent = ["alice@example.com"] }
        };

        var redacted = RunReportPrivacyRedactor.Redact(report, ["alice", "ALICE-DESKTOP"], "en-US");
        var json = RunReportJson.Serialize(redacted);

        Assert.Contains("[redacted]", json, StringComparison.Ordinal);
        foreach (var privateText in new[]
        {
            "alice", "ALICE-DESKTOP", "CPU-SECRET-7788", "REPAIR-SECRET-1234", @"C:\Users\alice\Documents\secret.ini",
            "00:11:22:33:44:55", "00-11-22-33-44-55", "0011.2233.4455", "192.168.1.55", "2001:db8::1", "alice@example.com"
        })
            Assert.DoesNotContain(privateText, json, StringComparison.OrdinalIgnoreCase);

        Assert.Contains("Teste", RunReportJson.Serialize(Sample()), StringComparison.Ordinal);
        Assert.Contains("ALICE-DESKTOP", RunReportJson.Serialize(report), StringComparison.Ordinal);
    }

    [Fact]
    public void RedactionKeepsTheProductNameWhenThePcSharesAWordWithIt()
    {
        var report = Sample() with
        {
            Plan = new RunReportPlan(
                [new RunReportPlannedTweak("power-plan", "Plano de energia NOVAIS boost")],
                [new RunReportPlannedTweak("game-mode", "Ligar o Modo de Jogo", TweakOutcomeReason.ManagedPc)]),
            ErrorsAndWarnings = Sample().ErrorsAndWarnings with
            {
                Errors = [new("apply", "PC NOVAIS sem acesso; o NOVAIS boost parou", "IOException")]
            }
        };

        var json = RunReportJson.Serialize(RunReportPrivacyRedactor.Redact(report, ["NOVAIS"], "pt-BR"));

        Assert.Contains("Plano de energia NOVAIS boost", json, StringComparison.Ordinal);
        Assert.Contains("Ligar o Modo de Jogo", json, StringComparison.Ordinal);
        Assert.Contains("\"managedPc\"", json, StringComparison.Ordinal);
        Assert.Contains("o NOVAIS boost parou", json, StringComparison.Ordinal);
        Assert.DoesNotContain("PC NOVAIS sem", json, StringComparison.Ordinal);
    }

    internal static RunReport Sample() => new()
    {
        Identification = new("Teste", Guid.Parse("11111111-2222-3333-4444-555555555555"), "1.2.3",
            DateTimeOffset.Parse("2026-12-06T12:00:00-03:00", CultureInfo.InvariantCulture), TimeSpan.FromMinutes(1), RunReportMode.Apply,
            TweakLevel.Competitive, "CS2", "competitive"),
        HardwareAndSystem = new("CPU de teste", [new("GPU de teste", "1.2.3")], 32, 6000, 2, "EXPO",
            ["NVMe 1 TB"], [new("Monitor de teste", 240, 360)], FormFactor.Desktop, false,
            "Windows 11", "26100", "Pro", "x64", ["Vanguard"]),
        DiagnosisBefore = new(80,
            [new("memory-pressure", "Memória alta", "Uso de memória elevado.", "Feche aplicativos.", Severity.Warning, 7)],
            [new("RAM-01", "RAM livre", 4, "GB")], [], [], []),
        Plan = new([new("game-mode", "Modo de Jogo")],
            [new("example", "Ajuste de exemplo", TweakOutcomeReason.AntiCheat, "Bloqueado por anti-cheat.")]),
        Protection = new(true, null, "backup-123", 2),
        TweakResults = [new("Modo de Jogo", new("game-mode", TweakOutcomeStatus.AppliedVerified,
            Values: [new("registry:value", "0", "1", "1", true)]), false)],
        Repairs = new([new("repair-clock", "Relógio", "completed")]),
        DiagnosisAfter = new(90, [], [],
            [new("memory-pressure", "Memória alta", "Uso de memória elevado.", "Feche aplicativos.", Severity.Warning)],
            [], [new("example-new", "Aviso novo", "Detalhe.", "Ação.", Severity.Info)]),
        Measurement = new(null, new("CS2", 5, 200, 210, 120, 130, 2.5, 2.2, 0.05,
            new(0.01, 0.09, 95), 1.5)),
        ErrorsAndWarnings = new([new("apply", "Falha de exemplo.", "IOException")], ["Verificação pendente."],
            [new("diagnostic", TimeSpan.FromSeconds(2))]),
        TesterOpinion = new(4, "Melhorou."),
        Consent = new(true, ["hardware", "results"], DateTimeOffset.Parse("2026-12-06T12:05:00-03:00", CultureInfo.InvariantCulture),
            "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef")
    };
}
