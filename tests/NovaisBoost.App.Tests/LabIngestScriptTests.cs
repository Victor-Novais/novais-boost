using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NovaisBoost.App.Tests;

public sealed class LabIngestScriptTests
{
    private sealed record Fixture(string Root, string LabRoot, string EvidencePath, string TweaksRoot, string ResultPath, string TweakPath);

    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("repository root");
    }

    private static string? PowerShell() => (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)
        .Select(folder => Path.Combine(folder, OperatingSystem.IsWindows() ? "pwsh.exe" : "pwsh")).FirstOrDefault(File.Exists);

    private static Fixture CreateFixture(int worseRounds = 0, bool corrupt = false)
    {
        var temp = Path.Combine(Path.GetTempPath(), "novais-lab-ingest-" + Guid.NewGuid().ToString("N"));
        var lab = Path.Combine(temp, "lab", "fake", "2026-12-06");
        var tweaks = Path.Combine(temp, "tweaks");
        var docs = Path.Combine(temp, "docs");
        Directory.CreateDirectory(lab);
        Directory.CreateDirectory(tweaks);
        Directory.CreateDirectory(docs);
        var result = Path.Combine(lab, "resultado.json");
        var tweak = Path.Combine(tweaks, "test-tweak.json");

        if (corrupt)
            File.WriteAllText(result, "{ not valid json");
        else
        {
            var evidence = new
            {
                schemaVersion = 1,
                kitId = "lab",
                evidenceId = "P-03",
                createdAt = "2026-12-06T12:00:00.0000000+00:00",
                status = "validated",
                machine = new { id = "fake-lab", manufacturer = "Fixture", model = "VM" },
                validation = new
                {
                    operatorConfirmed = true,
                    ciPassed = true,
                    ciRunUrl = "https://github.com/Victor-Novais/novais-boost/actions/runs/123",
                    hardwareClasses = new[] { "cpu-gpu-fixture" }
                },
                plans = new[] { "plan-cs2.json" },
                monitorRuns = new[] { new { side = "before" }, new { side = "after" } },
                tweakResults = new[]
                {
                    new { tweakId = "test-tweak", classes = new[] { new { classId = "cpu-gpu-fixture", n = 3, ci95 = new { low = 1.0, high = 2.0 }, worseRounds } } }
                }
            };
            File.WriteAllText(result, JsonSerializer.Serialize(evidence));
        }

        var tweakJson = """
            {
              "id": "test-tweak", "name": "Test tweak", "description": "test.description", "category": "Test",
              "level": "competitive", "evidence": "documented", "risk": "Low", "requiresReboot": false,
              "source": "https://example.com/official", "compat": { "hardware": [], "antiCheat": [], "os": { "windows": ["win10", "win11"] } },
              "actions": [{ "type": "registry", "hive": "currentUser", "path": "Software\\NOVAIS\\Test", "valueName": "Enabled", "operation": "set", "expected": { "kind": "dword", "value": 1 } }]
            }
            """;
        File.WriteAllText(tweak, tweakJson);
        var auditEvidence = Path.Combine(docs, "audit-evidence.json");
        File.WriteAllText(auditEvidence, "{\"mutation\":{\"score\":83.25,\"source\":\"CI\",\"date\":\"2026-12-06\"}}");
        return new Fixture(temp, Path.Combine(temp, "lab"), auditEvidence, tweaks, result, tweak);
    }

    private static (JsonDocument Evidence, string Output) Run(Fixture fixture)
    {
        var pwsh = PowerShell();
        if (pwsh is null) throw new InvalidOperationException("pwsh indisponível");
        var info = new ProcessStartInfo(pwsh) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var argument in new[]
        {
            "-NoProfile", "-File", Path.Combine(Root(), "scripts", "lab-ingest.ps1"),
            "-LabRoot", fixture.LabRoot, "-EvidencePath", fixture.EvidencePath, "-TweaksRoot", fixture.TweaksRoot, "-Confirm:$false"
        }) info.ArgumentList.Add(argument);
        using var process = Process.Start(info)!;
        var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
        Assert.True(process.WaitForExit(30_000));
        Assert.True(process.ExitCode == 0, output);
        return (JsonDocument.Parse(File.ReadAllText(fixture.EvidencePath)), output);
    }

    [Fact]
    public void LabIngestAcceptsGoodEvidencePreservesMutationAndPromotesWithBackup()
    {
        if (PowerShell() is null) return;
        var fixture = CreateFixture();
        try
        {
            var run = Run(fixture);
            using var evidence = run.Evidence;
            Assert.Contains("Resultados aceitos: 1", run.Output, StringComparison.Ordinal);
            Assert.Equal(83.25, evidence.RootElement.GetProperty("mutation").GetProperty("score").GetDouble());
            Assert.True(evidence.RootElement.TryGetProperty("labEvidence", out var labEvidence), evidence.RootElement.ToString());
            Assert.True(labEvidence.TryGetProperty("P-03", out var p03), evidence.RootElement.ToString() + Environment.NewLine + run.Output);
            Assert.Equal("validated", p03.GetProperty("status").GetString());
            Assert.Equal("measured", JsonDocument.Parse(File.ReadAllText(fixture.TweakPath)).RootElement.GetProperty("evidence").GetString());
            Assert.Single(Directory.GetDirectories(Path.Combine(fixture.LabRoot, "ingest-backups")));
        }
        finally { Directory.Delete(fixture.Root, recursive: true); }
    }

    [Fact]
    public void LabIngestDoesNotPromoteAnyTweakWithWorseRounds()
    {
        if (PowerShell() is null) return;
        var fixture = CreateFixture(worseRounds: 1);
        try
        {
            var run = Run(fixture);
            using var evidence = run.Evidence;
            Assert.Contains("Resultados aceitos: 1", run.Output, StringComparison.Ordinal);
            Assert.Equal("documented", JsonDocument.Parse(File.ReadAllText(fixture.TweakPath)).RootElement.GetProperty("evidence").GetString());
            Assert.False(evidence.RootElement.GetProperty("labIngest").GetProperty("tweakOutcomes")[0].GetProperty("promoted").GetBoolean());
        }
        finally { Directory.Delete(fixture.Root, recursive: true); }
    }

    [Fact]
    public void LabIngestRejectsCorruptJsonAndDoesNotCreatePxxEvidence()
    {
        if (PowerShell() is null) return;
        var fixture = CreateFixture(corrupt: true);
        try
        {
            var run = Run(fixture);
            using var evidence = run.Evidence;
            Assert.Contains("Resultados aceitos: 0; rejeitados: 1", run.Output, StringComparison.Ordinal);
            Assert.Equal(1, evidence.RootElement.GetProperty("labIngest").GetProperty("rejected").GetInt32());
            Assert.False(evidence.RootElement.GetProperty("labEvidence").TryGetProperty("P-03", out _));
            Assert.Equal("documented", JsonDocument.Parse(File.ReadAllText(fixture.TweakPath)).RootElement.GetProperty("evidence").GetString());
        }
        finally { Directory.Delete(fixture.Root, recursive: true); }
    }

    [Fact]
    public void LabIngestKeepsTheHistoryOfValidatedRunsAndIndexesTheNewestResult()
    {
        if (PowerShell() is null) return;
        var fixture = CreateFixture();
        try
        {
            var secondResult = Path.Combine(fixture.LabRoot, "second-machine", "2026-12-07", "resultado.json");
            Directory.CreateDirectory(Path.GetDirectoryName(secondResult)!);
            using var json = JsonDocument.Parse(File.ReadAllText(fixture.ResultPath));
            var second = JsonNode.Parse(json.RootElement.GetRawText())!;
            second["machine"]!["id"] = "second-lab";
            second["createdAt"] = "2026-12-07T12:00:00.0000000+00:00";
            File.WriteAllText(secondResult, second.ToJsonString());

            var run = Run(fixture);
            using var evidence = run.Evidence;
            var p03 = evidence.RootElement.GetProperty("labEvidence").GetProperty("P-03");
            Assert.Equal("second-machine/2026-12-07/resultado.json", p03.GetProperty("path").GetString()!.Replace('\\', '/'));
            Assert.Equal(2, p03.GetProperty("results").GetArrayLength());
            using var secondDocument = JsonDocument.Parse(File.ReadAllText(secondResult));
            Assert.Equal("second-lab", secondDocument.RootElement.GetProperty("machine").GetProperty("id").GetString());
        }
        finally { Directory.Delete(fixture.Root, recursive: true); }
    }
}
