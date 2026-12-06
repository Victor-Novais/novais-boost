using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class RunReportTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    [Fact]
    public void JsonSnapshotContainsTheTwelveSectionsInPlanOrder()
    {
        var actual = JsonSerializer.Serialize(Sample(), Json);
        var expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "run-report.json"));

        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), JsonNode.Parse(actual)));
        using var document = JsonDocument.Parse(actual);
        Assert.Equal(
            ["schemaVersion", "identification", "hardwareAndSystem", "diagnosisBefore", "plan", "protection", "tweakResults", "repairs", "diagnosisAfter", "measurement", "errorsAndWarnings", "testerOpinion", "consent"],
            document.RootElement.EnumerateObject().Select(property => property.Name));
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
